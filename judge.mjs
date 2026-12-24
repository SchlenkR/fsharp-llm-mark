import { execFile } from 'node:child_process'
import { randomUUID } from 'node:crypto'
import { chmodSync, cpSync, existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { promisify } from 'node:util'

const execute = promisify(execFile)

export const read = path => readFileSync(path, 'utf8').trim()
export async function imageId() {
    try {
        return (await execute('docker', ['image', 'inspect', '-f', '{{.Id}}', 'fsharp-llm-mark'])).stdout.trim()
    } catch (error) {
        throw Error(`Start Docker and build the container with: docker build -t fsharp-llm-mark compiler\n${error.stderr ?? error.message}`)
    }
}

const isStrict = dir => ['Given.fs', 'probes', 'extended', 'variants'].some(it => existsSync(join(dir, it)))

export const border = '// The LLM does not see the checks from here on.'

export function visibleTests(dir) {
    const parts = read(dir + '/tests.fs').split(border)
    if (parts.length !== 2) throw Error('Expected one border between visible and hidden checks in ' + dir)
    return parts[0].trim()
}

function checks(dir, tests) {
    if (isStrict(dir)) return read('compiler/prelude.fs') + '\n\n' + tests + '\n\nprintfn "BENCH_PASSED"\n'
    return `module Checks

open Solution

let equal expected found =
    if expected <> found then
        failwithf "Expected %A, got %A" expected found

${tests}

printfn "BENCH_PASSED"
`
}

/** Runs only the checks the LLM can see. Line numbers in the log refer to these checks. */
export async function rehearse(image, dir, code) {
    const visible = visibleTests(dir)
    const source = checks(dir, visible).replace(/\n\nprintfn "BENCH_PASSED"\n$/, '')
    const offset = source.slice(0, source.indexOf(visible)).split('\n').length - 1
    return { ...await judge(image, dir, code, source, false, true), offset }
}

/** The LLM may work on another task meanwhile, so nothing here blocks. Otherwise the measured times would be too long. */
export async function judge(image, dir, code, tests, buildOnly = false, visibleOnly = false) {
    const input = mkdtempSync(join(tmpdir(), 'fsharp-llm-mark-'))
    const name = 'fsharp-llm-mark-' + randomUUID()
    try {
        writeFileSync(join(input, 'Solution.fs'), code)
        writeFileSync(join(input, 'Contract.fs'), read(dir + '/Contract.fs'))
        writeFileSync(join(input, 'Checks.fs'), tests === undefined ? checks(dir, read(dir + '/tests.fs')) : tests + '\n\nprintfn "BENCH_PASSED"\n')

        for (const part of buildOnly || visibleOnly ? ['Given.fs'] : ['Given.fs', 'probes', 'extended'])
            if (existsSync(join(dir, part))) cpSync(join(dir, part), join(input, part), { recursive: true })

        // On Linux the container's unprivileged user sees the host file modes.
        for (const file of ['Solution.fs', 'Contract.fs', 'Checks.fs']) chmodSync(join(input, file), 0o644)
        chmodSync(input, 0o755)

        const result = await execute('docker', [
            'run', '--name', name, '--rm', '--network=none', '--read-only',
            '--cap-drop=ALL', '--security-opt=no-new-privileges', '--pids-limit=128',
            '--cpus=2', '--memory=1g', '--memory-swap=1g', '--tmpfs=/tmp:size=256m',
            '--mount', `type=bind,src=${input},dst=/input,readonly`, image, ...buildOnly ? [tests === undefined ? 'build' : 'link'] : []
        ], { timeout: 120000, maxBuffer: 128 * 1024, killSignal: 'SIGKILL' }).then(it => ({ ...it, code: 0 }), error => error)

        const log = (result.stdout || '') + (result.stderr || '')
        const built = /^BENCH_BUILT$/m.test(log)
        if (result.killed || result.code === 'ERR_CHILD_PROCESS_STDIO_MAXBUFFER') {
            await execute('docker', ['rm', '-f', name], { timeout: 5000 }).catch(() => {})
            return { status: 'limit', built, log: log.slice(-3000) }
        }
        if (typeof result.code !== 'number') throw result
        if (result.code === 10 && /error FS\d+/.test(log)) return { status: 'compile', built, log }
        if (result.code === 11 && /error FS\d+/.test(log)) return { status: 'contract', built, log }
        if (buildOnly && built && result.code === 0) return { status: 'pass', built, log }
        if (result.code === 14 || result.code === 13) return { status: 'design', built, log }
        if (result.code === 15) return { status: 'cases', built, log }
        if (result.code === 137) return { status: 'limit', built, log }
        if (built && /^BENCH_LINKED$/m.test(log) && [0, 12].includes(result.code)) {
            const passed = result.code === 0 && /^BENCH_PASSED$/m.test(log)
            return { status: passed ? 'pass' : 'tests', built, log }
        }
        throw Error('Docker or SDK failure: ' + log.slice(-2000))
    } finally {
        rmSync(input, { recursive: true, force: true })
    }
}
