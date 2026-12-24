import { readdirSync } from 'node:fs'
import { read, visibleTests } from './judge.mjs'

// Levels follow from the concepts a task needs, not from measured results.
export const levels = {
    core: { easy: ['27', '28'], medium: ['29', '30'], hard: ['31', '32'] },
    libraries: { easy: ['33', '34'], medium: ['35', '36'], hard: ['37', '38'] },
    builders: { easy: ['39', '40'], medium: ['41', '42'], hard: ['43', '44'] },
    design: { easy: ['45', '46'], medium: ['26', '47'], hard: ['48', '25'] }
}
const manuals = { 33: 'fshttp', 34: 'giraffe', 35: 'fsharp-data', 36: 'argu', 37: 'fparsec', 38: 'fscheck', core: 'fsharp', builders: 'builders', design: 'design' }

const folders = new Map(readdirSync('cases', { withFileTypes: true }).filter(it => it.isDirectory()).map(it => [it.name.slice(0, 2), it.name]))
export const allCases = Object.values(levels).flatMap(it => Object.values(it).flat())
for (const number of allCases) if (!folders.has(number)) throw Error('Missing folder for case ' + number)

export const caseName = number => folders.get(number)
export const caseDir = number => 'cases/' + caseName(number)
/** Accepts 37 and 37-lib-filter. */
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
