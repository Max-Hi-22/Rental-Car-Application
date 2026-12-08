import { readFileSync } from 'node:fs'
import { homedir } from 'node:os'
import { resolve } from 'node:path'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'
import tailwindcss from '@tailwindcss/vite'

export default defineConfig(({ command, mode }) => {
  // Local certificates are stored outside the repository. Build/test do not need them.
  const certDir = resolve(homedir(), '.car-rental')
  const https = command === 'serve' && mode !== 'test'
    ? {
        key: readFileSync(resolve(certDir, 'localhost.key')),
        cert: readFileSync(resolve(certDir, 'localhost.pem')),
      }
    : undefined

  return {
    plugins: [react(), tailwindcss()],
    server: {
      host: 'localhost',
      port: 5173,
      strictPort: true,
      https,
      proxy: {
        '/api': {
          target: 'https://localhost:7043',
          changeOrigin: true,
          // Only the local self-signed development certificate is exempted.
          secure: false,
        },
      },
    },
  }
})
