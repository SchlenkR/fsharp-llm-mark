import assert from 'node:assert/strict'
import { once } from 'node:events'
import { createServer } from 'node:http'
import { test } from 'node:test'
import { connect } from './model.mjs'

test('Only the supplied messages are sent', async () => {
    let request
    const server = createServer(async (req, res) => {
        let body = ''
        for await (const part of req) body += part
        request = { url: req.url, body: JSON.parse(body) }
        res.writeHead(200, { 'Content-Type': 'text/event-stream' })
        for (const [delta, finish_reason] of [[{ role: 'assistant', content: 'module Solution' }, null], [{}, 'stop']]) {
            const chunk = { id: 'test', model: 'test', choices: [{ index: 0, delta, finish_reason }] }
            res.write('data: ' + JSON.stringify(chunk) + '\n\n')
        }
        res.end('data: [DONE]\n\n')
    })
    server.listen(0, '127.0.0.1')
    try {
        await once(server, 'listening')
        const endpoint = 'http://127.0.0.1:' + server.address().port + '/v1'
        const { generate } = await connect({ url: endpoint, effort: 'low' })
        const answer = await generate('test', 'system', [{ role: 'user', content: 'task', timestamp: 0 }])
        assert.equal(answer.text, 'module Solution')
        assert.equal(request.url, '/v1/chat/completions')
        assert.deepEqual(request.body.messages.map(it => it.role), ['system', 'user'])
        assert.equal(request.body.tools?.length ?? 0, 0)
        assert.equal(request.body.temperature, 0)
        assert.equal(request.body.max_tokens, 65536)
        assert.equal(request.body.reasoning_effort, 'low')
        await assert.rejects(connect({ url: 'http://127.0.0.1' }))
    } finally {
        server.close()
    }
})

test('The run continues until the model calls finish', async () => {
    const replies = [
        [{ role: 'assistant', content: 'draft' }, 'stop'],
        [{ role: 'assistant', tool_calls: [{ index: 0, id: 'a', type: 'function', function: { name: 'finish', arguments: '{"code":"module Solution"}' } }] }, 'tool_calls']
    ]
    const requests = []
    const server = createServer(async (req, res) => {
        let body = ''
        for await (const part of req) body += part
        const [delta, reason] = replies[requests.length]
        requests.push(JSON.parse(body))
        res.writeHead(200, { 'Content-Type': 'text/event-stream' })
        for (const choice of [{ delta, finish_reason: null }, { delta: {}, finish_reason: reason }])
            res.write('data: ' + JSON.stringify({ id: 'test', model: 'test', choices: [{ index: 0, ...choice }] }) + '\n\n')
        res.end('data: [DONE]\n\n')
    })
    server.listen(0, '127.0.0.1')
    try {
        await once(server, 'listening')
        const { generate } = await connect({ url: 'http://127.0.0.1:' + server.address().port + '/v1' })
        let code
        const finish = {
            name: 'finish', label: 'Finish', description: 'Submit',
            parameters: { type: 'object', properties: { code: { type: 'string' } }, required: ['code'] },
            execute: async (_, input) => {
                code = input.code
                return { content: [{ type: 'text', text: 'Submitted.' }], details: {}, terminate: true }
            }
        }
        const answer = await generate('test', 'system', [{ role: 'user', content: 'task', timestamp: 0 }],
            { tools: [finish], finished: () => code !== undefined, reminder: 'go on' })
        assert.equal(code, 'module Solution')
        assert.equal(answer.calls.length, 2)
        assert.equal(requests[1].messages.at(-1).content, 'go on')
        assert.deepEqual(answer.drafts, ['draft', ''])
    } finally {
        server.close()
    }
})

async function scripted(replies, use) {
    const requests = []
    const server = createServer(async (req, res) => {
        let body = ''
        for await (const part of req) body += part
        const { status = 200, text, code, tokens = 10 } = replies[Math.min(requests.length, replies.length - 1)]
        requests.push(JSON.parse(body))
        if (status !== 200) {
            res.writeHead(status, { 'Content-Type': 'application/json' })
            return res.end(JSON.stringify({ error: { message: 'busy', code: status } }))
        }
        const delta = code ? { role: 'assistant', tool_calls: [{ index: 0, id: 'a', type: 'function', function: { name: 'finish', arguments: JSON.stringify({ code }) } }] }
            : { role: 'assistant', content: text }
        res.writeHead(200, { 'Content-Type': 'text/event-stream' })
        for (const chunk of [
            { choices: [{ index: 0, delta, finish_reason: null }] },
            { choices: [{ index: 0, delta: {}, finish_reason: code ? 'tool_calls' : 'stop' }], usage: { prompt_tokens: tokens - 1, completion_tokens: 1, total_tokens: tokens } }
        ]) res.write('data: ' + JSON.stringify({ id: 'test', model: 'test', ...chunk }) + '\n\n')
        res.end('data: [DONE]\n\n')
    })
    server.listen(0, '127.0.0.1')
    try {
        await once(server, 'listening')
        const { generate } = await connect({ url: 'http://127.0.0.1:' + server.address().port + '/v1', retryDelay: 1 })
        let code
        const finish = {
            name: 'finish', label: 'finish', description: 'Submit',
            parameters: { type: 'object', properties: { code: { type: 'string' } }, required: ['code'] },
            execute: async (_, input) => {
                code = input.code
                return { content: [{ type: 'text', text: 'Submitted.' }], details: {}, terminate: true }
            }
        }
        const answer = await generate('test', 'system', [{ role: 'user', content: 'the task', timestamp: 0 }],
            { tools: [finish], finished: () => code !== undefined, reminder: 'go on', ...use })
        return { answer, requests, code }
    } finally {
        server.close()
    }
}

const compaction = { threshold: 1000, keepRecentTokens: 200, summaryTokens: 100 }

test('A context above the threshold is replaced by a summary', async () => {
    const { answer, requests, code } = await scripted(
        [{ text: 'long draft '.repeat(400), tokens: 1200 }, { text: 'the checkpoint', tokens: 1300 }, { code: 'module Solution' }], { compaction })
    assert.equal(code, 'module Solution')
    assert.deepEqual(answer.calls.map(it => it.kind), ['step', 'compaction', 'step'])
    assert.equal(answer.compactions[0].summary.includes('the checkpoint'), true)
    assert.match(JSON.stringify(requests[1].messages), /the task/)
    const last = JSON.stringify(requests[2].messages)
    assert.match(last, /the checkpoint/)
    assert.doesNotMatch(last, /long draft/)
    assert.equal(answer.totalTokens, 2510)
})

test('The token limit ends a run that never finishes', async () => {
    const { answer, code } = await scripted([{ text: 'thinking', tokens: 400 }], { tokenLimit: 1000 })
    assert.equal(code, undefined)
    assert.equal(answer.calls.length, 3)
})

test('A busy provider is asked again without repeating the conversation', async () => {
    const { answer, requests, code } = await scripted([{ status: 503 }, { code: 'module Solution' }], {})
    assert.equal(code, 'module Solution')
    assert.equal(answer.calls.length, 1)
    assert.deepEqual(requests[1].messages, requests[0].messages)
})

test('An unreachable server is an error and not an empty answer', async () => {
    const { generate } = await connect({ url: 'http://127.0.0.1:9/v1' })
    await assert.rejects(generate('test', 'system', [{ role: 'user', content: 'task', timestamp: 0 }]))
})
