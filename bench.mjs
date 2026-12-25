import { existsSync, mkdirSync, readFileSync, readdirSync, writeFileSync } from 'node:fs'
import { parseArgs } from 'node:util'
import { allCases, caseDir, caseName, caseNumber, documentation, taskPrompt } from './cases.mjs'
import { imageId, judge, read } from './judge.mjs'
import { connect } from './model.mjs'
import { report } from './report.mjs'
import { workspace } from './workspace.mjs'

const help = `node bench.mjs <command>

list                          all tasks
prompts [--cases 51,61]       the prompts of both modes
test    [--cases ...]         check the reference solutions and the deliberately wrong ones
check   [--cases ...]         check the recorded answers again and compare with results/results.csv
run --url URL --model NAME    run the benchmark against an OpenAI-compatible server
report runs/RUN               solved tasks, steps, tokens and time

Options of run:   --cases 51,61   --modes knowledge,practice   --repeat 1   --jobs 1
                  --effort low|medium|high|xhigh|max   --max-tokens 65536
Options of test and check:   --jobs 1
The environment variable LLM_API_KEY holds the key if the server needs one.`

const { positionals: [command, ...rest], values } = parseArgs({
    allowPositionals: true,
    options: {
        cases: { type: 'string' }, url: { type: 'string' }, model: { type: 'string' }, modes: { type: 'string', default: 'knowledge,practice' },
        repeat: { type: 'string', default: '1' }, jobs: { type: 'string', default: '1' }, effort: { type: 'string' }, 'max-tokens': { type: 'string', default: '65536' }
    }
})
let cases = []
const systems = { knowledge: read('system-knowledge.md'), practice: read('system-practice.md') }

const number = (name, highest) => {
    const value = Number(values[name])
    if (!Number.isSafeInteger(value) || value < 1 || value > highest) throw Error(`Use --${name} between 1 and ${highest}`)
    return value
}

const reminder = 'You have not called finish yet. Continue, or call finish when Solution.fs is ready.'
// The documentation is sent again with every turn and counts only once.
const tokenLimit = 2_000_000
const compaction = { threshold: 400_000, keepRecentTokens: 20_000, summaryTokens: 13_107 }

function sourceFile(text) {
    // Some answers break the fence with stray spaces, which says nothing about F#.
    const tidy = text.replace(/^(?:`[ \t]*){3}(?=[^`\n]*$)/gm, '```')
    const fence = /^`{3}[^\n]*\n([\s\S]*?)^`{3}\s*$/m.exec(tidy)
    return (fence?.[1] ?? tidy).trim().replace(/^`{3}(?:fs|fsharp|f#)?\s*$/gim, '').trim()
}

async function solve(generate, image, { model, task, mode }) {
    const dir = caseDir(task)
    const messages = [{ role: 'user', content: taskPrompt(task, mode), timestamp: Date.now() }]
    if (mode === 'knowledge') {
        const answer = await generate(model, systems[mode], messages)
        const code = sourceFile(answer.text)
        return { ...answer, code, ...await judge(image, dir, code) }
    }
    const { tools, steps, state } = workspace(image, dir)
    const answer = await generate(model, systems[mode], messages, {
        tools, finished: () => state.finished, reminder, tokenLimit, compaction, repeated: Math.round(documentation(task).length / 4)
    })
    // Whoever runs out of tokens hands in what the file contains.
    return { ...answer, finished: state.finished, steps, code: state.code, ...await judge(image, dir, state.code) }
}

async function inParallel(queue, work) {
    const worker = async () => { for (const it of queue) await work(it) }
    await Promise.all(Array.from({ length: number('jobs', 10) }, worker))
}

async function run() {
    const modes = values.modes.split(',')
    if (modes.some(it => !systems[it])) throw Error('Use --modes knowledge,practice or one of them')
    if (!values.url || !values.model) throw Error('Supply --url and --model')
    if (values.effort && !['low', 'medium', 'high', 'xhigh', 'max'].includes(values.effort)) throw Error('Use --effort low, medium, high, xhigh or max')
    const settings = { url: values.url, effort: values.effort, maxTokens: number('max-tokens', 393216) }
    const { generate, version } = await connect({ ...settings, apiKey: process.env.LLM_API_KEY })
    const image = await imageId()
    const plan = Array.from({ length: number('repeat', 100) }, (_, index) => index + 1)
        .flatMap(round => cases.flatMap(task => modes.map(mode => ({ model: values.model, task, mode, round }))))

    const out = 'runs/' + new Date().toISOString().replaceAll(':', '-')
    mkdirSync(out, { recursive: true })
    const save = (name, data) => writeFileSync(`${out}/${name}`, JSON.stringify(data, null, 2) + '\n')
    save('run.json', { ...settings, model: values.model, temperature: 0, ragents: version, image, tokenLimit, compaction, systems, plan })
    console.log(out, plan.length, 'answers')

    let finished = 0
    await inParallel(plan.entries(), async ([index, item]) => {
        const folder = String(index + 1).padStart(4, '0')
        mkdirSync(`${out}/${folder}`)
        try {
            const { code, ...result } = await solve(generate, image, item)
            writeFileSync(`${out}/${folder}/Solution.fs`, code + '\n')
            save(folder + '/result.json', { ...item, ...result })
            finished++
            console.log(folder, caseName(item.task), item.mode, result.status, `${result.calls.length} steps, ${result.output} tokens, ${Math.round(result.ms / 1000)} s`)
        } catch (error) {
            save(folder + '/error.json', { ...item, message: error.message })
            console.error(folder, caseName(item.task), item.mode, 'incomplete:', error.message)
            process.exitCode = 1
            // The address or the name of the LLM is probably wrong.
            if (index === 0 && !finished) process.exit()
        }
    })
    console.log(`node bench.mjs report ${out}`)
}

/** The reference has to pass, a file such as bad-tests-x.fs has to fail with the outcome in its name. */
function testCase(task) {
    const dir = caseDir(task)
    const variants = existsSync(dir + '/variants') ? readdirSync(dir + '/variants').sort().map(it => 'variants/' + it) : []
    return ['reference.fs', ...variants].map(file => {
        const [kind, outcome] = file.split('/').at(-1).split('-')
        return { name: file, expected: kind === 'bad' ? outcome : 'pass', code: read(`${dir}/${file}`) }
    })
}

function checkCase(task) {
    const [head, ...rows] = read('results/results.csv').split('\n').map(it => it.split(','))
    const column = name => head.indexOf(name)
    return rows.filter(it => it[column('task')] === caseName(task)).map(it => {
        const name = `${it[column('llm')]}-${it[column('mode')]}`
        return { name, expected: it[column('result')], code: read(`results/answers/${caseName(task)}/${name}.fs`) }
    })
}

async function compare(programs) {
    const image = await imageId()
    const queue = cases.flatMap(task => programs(task).map(it => ({ ...it, task }))).values()
    let same = 0, different = 0
    await inParallel(queue, async ({ task, name, expected, code }) => {
        const { status, log } = await judge(image, caseDir(task), code)
        if (status === expected) same++
        else different++
        console.log(status === expected ? 'ok       ' : 'DIFFERENT', caseName(task), name, status, status === expected ? '' : `instead of ${expected}\n${log.slice(-1500)}`)
    })
    console.log(`${same} as expected, ${different} different`)
    if (different) process.exitCode = 1
}

const commands = {
    list: () => console.log(cases.map(caseName).join('\n')),
    prompts: () => {
        for (const mode of Object.keys(systems)) {
            console.log(`# System prompt, ${mode}\n\n${systems[mode]}\n`)
            for (const task of cases) console.log(`# ${caseName(task)}, ${mode}\n\n${taskPrompt(task, mode)}\n`)
        }
    },
    test: () => compare(testCase),
    check: () => compare(checkCase),
    run,
    report: () => console.log(report(rest[0]))
}
try {
    cases = [...new Set(values.cases?.split(',').map(caseNumber) ?? allCases)]
    await (commands[command] ?? (() => console.log(help)))()
} catch (error) {
    console.error(error.message)
    process.exitCode = 1
}
