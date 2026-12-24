import { createRequire } from 'node:module'
import { dirname, join } from 'node:path'
import { setTimeout as sleep } from 'node:timers/promises'
import { pathToFileURL } from 'node:url'

const CONTEXT_WINDOW = 1048576
const MAX_RETRIES = 8
// RAgents' wording for a checkpoint that replaces the whole history.
const CONTINUE = 'Continue the current task from the checkpoint. Completed tool calls need no repetition.'

/** url is the address of an OpenAI-compatible server and ends in /v1. */
export async function connect({ url, apiKey = 'none', maxTokens = 65536, effort, retryDelay = 15000 }) {
    if (!/^https?:\/\/.+\/v1\/?$/.test(url)) throw Error('Use a --url that ends in /v1')
    // RAgents publishes its packages as TypeScript sources. ensureHostLinks makes them find each other.
    const manifest = createRequire(import.meta.url).resolve('@schlenkr/ragents/package.json')
    const root = dirname(manifest)
    const require = createRequire(manifest)
    const { ensureHostLinks } = await import(pathToFileURL(join(root, 'scripts/package/host-links.mjs')))
    ensureHostLinks(root)
    const { tsImport } = await import(pathToFileURL(require.resolve('tsx/esm/api')))
    const load = file => tsImport(join(root, 'packages', file), import.meta.url)
    const { stream } = await load('ai/src/api/ai-sdk.ts')
    const { isRetryableAssistantError } = await load('ai/src/utils/retry.ts')
    const { Agent } = await load('agent/src/loop/agent.ts')
    const { contextMessages } = await load('agent/src/core/context-log.ts')
    const { convertToLlm } = await load('agent/src/core/messages.ts')
    const { compact, estimateContextUsage, estimateTokens, prepareCompaction } = await load('agent/src/core/compaction/compaction.ts')
    const version = require('./package.json').version

    const retryable = message => isRetryableAssistantError(message) || /in_flight/.test(message.errorMessage ?? '')

    async function generate(id, systemPrompt, messages, { tools = [], finished = () => true, reminder, tokenLimit = Infinity, compaction, repeated = 0 } = {}) {
        const model = {
            id, name: id, api: 'openai-completions', provider: 'custom',
            baseUrl: url, sdk: 'openai-compatible',
            reasoning: Boolean(effort), input: ['text'], contextWindow: CONTEXT_WINDOW, maxTokens, compaction,
            cost: { input: 0, output: 0, cacheRead: 0, cacheWrite: 0 }
        }
        const calls = []
        const compactions = []
        const log = []
        const start = Date.now()
        const sum = key => calls.reduce((n, call) => n + (call[key] ?? 0), 0)
        const spent = () => sum('totalTokens') - repeated * Math.max(0, calls.length - 1)
        let sent, failure

        const request = (target, context, options, limit) => {
            sent = Date.now()
            return stream(target, context, {
                apiKey, maxTokens: limit, reasoningEffort: effort, temperature: 0, cacheRetention: 'short',
                maxRetries: 0, signal: AbortSignal.any([options.signal, AbortSignal.timeout(4 * 3600000)].filter(Boolean))
            })
        }
        const track = ({ usage, stopReason, content }, kind) => {
            const { input, output, cacheRead, cacheWrite, reasoning, totalTokens } = usage
            calls.push({ kind, ms: Date.now() - sent, input, output, cacheRead, cacheWrite, reasoning, totalTokens,
                stop: stopReason, tools: content.filter(it => it.type === 'toolCall').map(it => it.name) })
            sent = undefined
        }
        const append = entry => log.push({ id: String(log.length), ...entry })

        async function checkpoint(signal) {
            const tokensOf = entries => entries.reduce((n, it) => n + (it.kind === 'message' ? estimateTokens(it.message) : 0), 0)
            let preparation = prepareCompaction(log, compaction)
            const kept = preparation ? tokensOf(log.slice(log.findIndex(it => it.id === preparation.firstKeptId))) : Infinity
            if (kept > compaction.keepRecentTokens) {
                append({ kind: 'message', message: { role: 'user', content: CONTINUE, timestamp: Date.now() } })
                preparation = prepareCompaction(log, compaction, { toolResultIds: [], firstKeptId: log.at(-1).id })
            }
            const result = await compact(preparation, model, apiKey, undefined, undefined, signal, effort, async (target, context, options) => {
                const answer = request(target, context, options, options.maxTokens)
                track(await answer.result(), 'compaction')
                return answer
            })
            append({ kind: 'compaction', timestamp: Date.now(), ...result })
            compactions.push({ tokensBefore: result.tokensBefore, summary: result.summary })
        }

        const agent = new Agent({
            initialState: { model, systemPrompt, tools },
            toolExecution: 'sequential',
            convertToLlm,
            transformContext: async (_, signal) => {
                try {
                    if (compaction && estimateContextUsage(log, CONTEXT_WINDOW).tokens > compaction.threshold) await checkpoint(signal)
                } catch (error) {
                    failure = error
                    agent.abort()
                }
                return contextMessages(log, CONTEXT_WINDOW)
            },
            prepareNextTurn: () => { if (spent() >= tokenLimit && !finished()) agent.abort() },
            streamFn: (target, context, options) => request(target, context, options, maxTokens)
        })
        agent.subscribe(event => {
            if (event.type !== 'message_end') return
            const { message } = event
            if (message.role === 'assistant') {
                if (['error', 'aborted'].includes(message.stopReason)) return
                track(message, 'step')
            }
            append({ kind: 'message', message })
        })

        let next = messages
        for (let retries = 0; ;) {
            if (next) await agent.prompt(next)
            else await agent.continue()
            if (failure) throw failure
            const last = agent.state.messages.at(-1)
            if (last.stopReason === 'error') {
                if (!retryable(last) || retries === MAX_RETRIES)
                    throw Error((last.errorMessage || 'RAgents stopped').replaceAll(apiKey, '[key]').slice(0, 500))
                agent.state.messages = agent.state.messages.slice(0, -1)
                await sleep(retryDelay * ++retries)
                next = undefined
                continue
            }
            if (finished() || spent() >= tokenLimit) break
            if (last.stopReason === 'aborted') throw Error('RAgents stopped')
            next = [{ role: 'user', content: reminder, timestamp: Date.now() }]
        }

        const answers = log.filter(it => it.kind === 'message' && it.message.role === 'assistant').map(it => it.message)
        const textOf = message => message.content.filter(it => it.type === 'text').map(it => it.text).join('')
        const steps = calls.filter(it => it.kind === 'step')
        return { text: answers.length ? textOf(answers.at(-1)) : '', drafts: answers.map(textOf),
            calls, compactions, ms: sum('ms'), elapsedMs: Date.now() - start, input: sum('input'), output: sum('output'),
            cacheRead: sum('cacheRead'), cacheWrite: sum('cacheWrite'), reasoning: sum('reasoning'), totalTokens: sum('totalTokens'),
            stop: steps.at(-1)?.stop }
    }
    return { version, generate }
}
