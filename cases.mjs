import { readdirSync } from 'node:fs'
import { read, visibleTests } from './judge.mjs'

// Levels follow from the concepts a task needs, not from measured results.
export const levels = {
    core: { easy: ['51', '52'], medium: ['53', '54'], hard: ['55', '56'] },
    libraries: { easy: ['57', '58'], medium: ['59', '60'], hard: ['61', '62'] },
    builders: { easy: ['63', '64'], medium: ['65', '66'], hard: ['67', '68'] },
    design: { easy: ['69', '70'], medium: ['71', '72'], hard: ['73', '74'] }
}
const manuals = { 57: 'fshttp', 58: 'giraffe', 59: 'fsharp-data', 60: 'argu', 61: 'fparsec', 62: 'fscheck', core: 'fsharp', builders: 'builders', design: 'design' }

const folders = new Map(readdirSync('cases', { withFileTypes: true }).filter(it => it.isDirectory()).map(it => [it.name.slice(0, 2), it.name]))
export const allCases = Object.values(levels).flatMap(it => Object.values(it).flat())
for (const number of allCases) if (!folders.has(number)) throw Error('Missing folder for case ' + number)

export const caseName = number => folders.get(number)
export const caseDir = number => 'cases/' + caseName(number)
/** Accepts 61 and 61-lib-queries. */
export function caseNumber(key) {
    const number = key.slice(0, 2)
    if (!allCases.includes(number) || ![number, caseName(number)].includes(key)) throw Error('Unknown case: ' + key)
    return number
}

export function documentation(number) {
    const [discipline] = Object.entries(levels).find(([, level]) => Object.values(level).flat().includes(number))
    return read(`docs/${manuals[number] ?? manuals[discipline]}.md`)
}

export function taskPrompt(number, mode) {
    const dir = caseDir(number)
    const prompt = read(dir + '/prompt.md') + '\n\nContract.fs\n' + read(dir + '/Contract.fs')
    return mode === 'knowledge' ? prompt
        : [prompt, 'Tests.fs\n' + visibleTests(dir), 'Reference documentation', documentation(number)].join('\n\n')
}
