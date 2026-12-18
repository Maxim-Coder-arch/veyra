import { createReadStream, existsSync, statSync } from 'node:fs'
import {
  createServer,
  request as httpRequest,
  type IncomingMessage,
  type ServerResponse
} from 'node:http'
import { request as httpsRequest } from 'node:https'
import type { AddressInfo } from 'node:net'
import { extname, join, normalize, resolve } from 'node:path'

const contentTypes: Record<string, string> = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.svg': 'image/svg+xml',
  '.png': 'image/png',
  '.webp': 'image/webp',
  '.jpg': 'image/jpeg',
  '.jpeg': 'image/jpeg',
  '.woff': 'font/woff',
  '.woff2': 'font/woff2',
  '.ico': 'image/x-icon',
  '.mp4': 'video/mp4'
}

const proxyApi = (
  backendUrl: string,
  request: IncomingMessage,
  response: ServerResponse
): void => {
  const target = new URL(request.url ?? '/', backendUrl)
  const client = target.protocol === 'https:' ? httpsRequest : httpRequest

  const proxyRequest = client(
    {
      protocol: target.protocol,
      hostname: target.hostname,
      port: target.port,
      method: request.method,
      path: `${target.pathname}${target.search}`,
      headers: { ...request.headers, host: target.host }
    },
    (proxyResponse) => {
      response.writeHead(proxyResponse.statusCode ?? 502, proxyResponse.headers)
      proxyResponse.pipe(response)
    }
  )

  proxyRequest.on('error', () => {
    if (!response.headersSent) {
      response.writeHead(502, { 'Content-Type': 'application/json; charset=utf-8' })
    }

    response.end(JSON.stringify({ message: 'Сервер недоступен' }))
  })

  request.pipe(proxyRequest)
}

const serveStatic = (
  rootDir: string,
  request: IncomingMessage,
  response: ServerResponse
): void => {
  const urlPath = decodeURIComponent((request.url ?? '/').split('?')[0])
  const relative = urlPath === '/' ? 'index.html' : urlPath.replace(/^\/+/, '')
  const filePath = resolve(rootDir, normalize(relative))

  if (!filePath.startsWith(rootDir)) {
    response.writeHead(403)
    response.end()
    return
  }

  const targetPath =
    existsSync(filePath) && statSync(filePath).isFile()
      ? filePath
      : join(rootDir, 'index.html')
  const contentType = contentTypes[extname(targetPath).toLowerCase()] ?? 'application/octet-stream'

  response.writeHead(200, { 'Content-Type': contentType })
  createReadStream(targetPath).pipe(response)
}

export const startRendererServer = (rootDir: string, backendUrl: string): Promise<string> => {
  const root = resolve(rootDir)

  return new Promise((resolveServer, reject) => {
    const server = createServer((request, response) => {
      const url = request.url ?? ''

      if (url === '/api' || url.startsWith('/api/')) {
        proxyApi(backendUrl, request, response)
        return
      }

      serveStatic(root, request, response)
    })

    server.on('error', reject)
    server.listen(0, '127.0.0.1', () => {
      const address = server.address() as AddressInfo
      resolveServer(`http://127.0.0.1:${address.port}`)
    })
  })
}
