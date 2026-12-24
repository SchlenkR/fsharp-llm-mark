import { judge, rehearse } from './judge.mjs'

const text = description => ({ type: 'string', description })
const tool = (name, description, properties, use) => ({
    name, label: name, description,
    parameters: { type: 'object', properties, required: Object.keys(properties), additionalProperties: false },
    execute: async (_, input) => {
        const result = await use(input)
        const { reply, terminate } = typeof result === 'string' ? { reply: result } : result
        return { content: [{ type: 'text', text: reply }], details: {}, terminate }
    }
})

function diagnostics(log) {
    const lines = log.split('\n').filter(it => /\b(error|warning) [A-Z]+\d+/.test(it))
        .map(it => it.trim().replace(/^\/tmp\/(work|tmp\.\w+)\/(checks\/)?/, '').replace(/^Checks\.fs/, 'Tests.fs').replace(/ \[[^\]]*\.fsproj\]$/, ''))
    return [...new Set(lines)].join('\n').slice(0, 8000)
}

function failure(log, offset) {
    const after = log.split('BENCH_LINKED').at(-1).split('\n').filter(it => !/verifying workloads/.test(it)).join('\n').trim()
    const trace = after.split('\n').findIndex(it => /^\s+at /.test(it))
    const message = (trace < 0 ? after : after.split('\n').slice(0, trace).join('\n')).replace(/^Unhandled exception\. /, '')
    const line = /Checks\.fs:line (\d+)/.exec(after)?.[1]
    return (message.slice(0, 4000) + (line > offset ? `\nTests.fs, line ${line - offset}` : '')).trim()
}

/** The file Solution.fs and the tools an LLM has in the Practice part. */
export function workspace(image, dir) {
    const steps = []
    const state = { code: '', finished: false }
    const note = (kind, status, reply) => {
        steps.push({ kind, status, code: state.code, reply })
        return reply
    }
    const missing = 'Solution.fs is still empty. Write it first.'
    const tools = [
        tool('write', 'Replace the whole content of Solution.fs.', { content: text('The complete F# source file') }, ({ content }) => {
            state.code = content
            return 'Written.'
        }),
        tool('edit', 'Replace one passage of Solution.fs. The old text has to occur exactly once.', { old: text('Exact text to replace'), new: text('Text to put in its place') }, input => {
            const count = input.old ? state.code.split(input.old).length - 1 : 0
            if (count !== 1) return `Not changed. The old text occurs ${count} times.`
            state.code = state.code.replace(input.old, () => input.new)
            return 'Changed.'
        }),
        tool('build', 'Compile Solution.fs together with Contract.fs and get the messages of the F# compiler. Runs nothing.', {}, async () => {
            if (!state.code.trim()) return missing
            const { status, log } = await judge(image, dir, state.code, undefined, true)
            const messages = diagnostics(log)
            return note('build', status, (status === 'pass' ? 'Build succeeded.' : 'Build failed.') + (messages && '\n' + messages))
        }),
        tool('test', 'Compile everything and run Tests.fs. Stops at the first test that fails.', {}, async () => {
            if (!state.code.trim()) return missing
            const { status, built, log, offset } = await rehearse(image, dir, state.code)
            if (status === 'pass') return note('test', status, 'All tests in Tests.fs passed.')
            if (status === 'limit') return note('test', status, 'The tests were stopped. They ran too long or needed too much memory.')
            if (status !== 'tests' || !/BENCH_LINKED/.test(log)) return note('test', built ? 'contract' : 'compile', 'Build failed.\n' + diagnostics(log))
            return note('test', status, 'A test failed.\n' + failure(log, offset))
        }),
        tool('finish', 'Hand in Solution.fs as it is now. This ends the work.', {}, () => {
            if (!state.code.trim()) return missing
            state.finished = true
            return { reply: 'Handed in.', terminate: true }
        })
    ]
    return { tools, steps, state }
}
