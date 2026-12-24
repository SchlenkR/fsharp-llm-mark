import { existsSync, readFileSync } from 'node:fs'
import { caseName } from './cases.mjs'

const row = cells => `| ${cells.join(' | ')} |`
const table = (names, rows) => [row(names), row(names.map((_, index) => index ? '---:' : '---')), ...rows.map(row)].join('\n')

export function report(folder) {
    if (!folder || !existsSync(folder + '/run.json')) throw Error('Supply the folder of a run, for example runs/2026-12-24T12-00-00.000Z')
    const load = name => JSON.parse(readFileSync(`${folder}/${name}`, 'utf8'))
    const { model, plan, effort, maxTokens } = load('run.json')
    const answers = plan.map((_, index) => String(index + 1).padStart(4, '0') + '/result.json').filter(it => existsSync(`${folder}/${it}`)).map(load)
    const parts = [...new Set(answers.map(it => it.part))]
    const overview = parts.map(part => {
        const own = answers.filter(it => it.part === part)
        const solved = own.filter(it => it.status === 'pass')
        const average = value => Math.round(own.reduce((total, it) => total + value(it), 0) / own.length)
        return [part, `${solved.length} of ${own.length}`, average(it => it.calls.length), average(it => it.output), average(it => it.reasoning ?? 0), average(it => it.elapsedMs / 1000)]
    })
    return `# ${model}

${answers.length} of ${plan.length} answers, reasoning effort ${effort ?? 'left to the server'}, at most ${maxTokens} tokens per answer.

Steps, tokens and seconds are averages over all tasks, solved or not. The time includes builds and tests.

${table(['Part', 'Solved', 'Steps', 'Tokens written', 'of which reasoning', 'Seconds'], overview)}

${table(['Task', 'Part', 'Result', 'Steps', 'Tokens written'], answers.map(it => [caseName(it.task), it.part, it.status, it.calls.length, it.output]))}`
}
