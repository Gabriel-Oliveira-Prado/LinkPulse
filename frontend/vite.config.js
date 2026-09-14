import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import { fileURLToPath } from 'node:url';

const frontendDirectory = fileURLToPath(new URL('.', import.meta.url));
const loopbackHosts = new Set(['localhost', '127.0.0.1', '[::1]', '::1']);

export function securityHeaders(development = false) {
  return {
    'Content-Security-Policy': [
      "default-src 'none'",
      `script-src 'self'${development ? " 'unsafe-inline'" : ''}`,
      "script-src-attr 'none'",
      "style-src 'self' 'unsafe-inline'",
      "img-src 'self' data: blob:",
      "font-src 'self'",
      `connect-src 'self'${development ? ' ws://localhost:* ws://127.0.0.1:* ws://[::1]:*' : ''}`,
      "object-src 'none'", "base-uri 'none'", "form-action 'self'",
      "frame-ancestors 'none'", "frame-src 'none'"
    ].join('; '),
    'Permissions-Policy': 'camera=(), microphone=(), geolocation=(), payment=(), usb=(), display-capture=()',
    'X-Content-Type-Options': 'nosniff',
    'X-Frame-Options': 'DENY',
    'Referrer-Policy': 'strict-origin-when-cross-origin'
  };
}

const sensitiveDirectories = new Set([
  '.git', '.svn', '.hg', '.idea', '.vscode', '.vs', '.linkpulse',
  'bin', 'obj', 'node_modules', 'secrets', 'private', 'backup', 'backups'
]);

const sensitiveFileNames = new Set([
  'aspire.config.json', 'directory.build.props', 'directory.build.targets',
  'global.json', 'web.config', 'secrets.json', '.npmrc', '.yarnrc.yml',
  'package.json', 'package-lock.json', 'pnpm-lock.yaml', 'yarn.lock',
  'vite.config.js', 'vite.config.test.js', 'eslint.config.js'
]);

const sensitiveExtensions = [
  '.db', '.db-wal', '.db-shm', '.db-journal', '.pem', '.key', '.pfx',
  '.p12', '.cer', '.der', '.snk'
];

export function isSensitiveRequest(rawUrl = '/') {
  let pathname;
  try {
    pathname = new URL(rawUrl, 'http://localhost').pathname;
    for (let pass = 0; pass < 2; pass += 1) {
      const decoded = decodeURIComponent(pathname);
      if (decoded === pathname) break;
      pathname = decoded;
    }
  } catch {
    return true;
  }

  pathname = pathname.replaceAll('\\', '/');
  const segments = pathname.split('/').filter(Boolean);
  if (segments.some((segment) => segment === '.' || segment === '..')) {
    return true;
  }

  /* Apenas os pacotes otimizados e o cliente interno do Vite podem sair de node_modules. */
  const normalizedPath = pathname.toLowerCase();
  if (normalizedPath.startsWith('/node_modules/.vite/') ||
      normalizedPath.startsWith('/node_modules/vite/dist/client/')) {
    return false;
  }

  if (segments.some((segment) => sensitiveDirectories.has(segment.toLowerCase()))) {
    return true;
  }

  return segments.some((segment) => {
    const fileName = segment.toLowerCase();
    return fileName === '.env' ||
      fileName.startsWith('.env.') ||
      sensitiveFileNames.has(fileName) ||
      (fileName.startsWith('appsettings') && fileName.endsWith('.json')) ||
      sensitiveExtensions.some((extension) => fileName.endsWith(extension));
  });
}

function localDevelopmentGuard() {
  let preview = false;
  const guard = (request, response, next) => {
    let hostname;
    try {
      hostname = new URL(`http://${request.headers.host}`).hostname;
    } catch {
      hostname = '';
    }
    if (!loopbackHosts.has(hostname)) {
      response.statusCode = 403;
      response.setHeader('Cache-Control', 'no-store');
      response.end();
      return;
    }
    if (isSensitiveRequest(request.url)) {
      response.statusCode = 404;
      response.setHeader('Cache-Control', 'no-store');
      response.end();
      return;
    }
    next();
  };
  return {
    name: 'linkpulse-local-development-guard',
    config(_config, environment) {
      preview = environment.isPreview === true;
    },
    configResolved(config) {
      if (config.command === 'build') {
        if (config.build.sourcemap) {
          throw new Error('Source maps não podem ser publicados no bundle do LinkPulse.');
        }
        return;
      }
      // O próprio Vite define NODE_ENV=production no preview local do bundle.
      const runtime = [preview ? undefined : process.env.NODE_ENV, process.env.ASPNETCORE_ENVIRONMENT,
        process.env.DOTNET_ENVIRONMENT].map(value => value?.toLowerCase());
      if ((!preview && config.mode === 'production') ||
          runtime.some(value => value === 'production' || value === 'staging')) {
        throw new Error('Publique o dist em wwwroot. Vite dev/preview é exclusivo para testes locais.');
      }
      const options = preview ? config.preview : config.server;
      if (!loopbackHosts.has(options.host)) {
        throw new Error('Vite dev/preview deve escutar somente em localhost, 127.0.0.1 ou ::1.');
      }
    },
    configureServer(server) {
      server.middlewares.use(guard);
    },
    configurePreviewServer(server) {
      server.middlewares.use(guard);
    }
  };
}

export default defineConfig({
  plugins: [localDevelopmentGuard(), react()],
  build: { sourcemap: false },
  preview: {
    host: '127.0.0.1',
    cors: false,
    headers: securityHeaders()
  },
  server: {
    host: '127.0.0.1',
    cors: false,
    headers: securityHeaders(true),
    fs: {
      strict: true,
      allow: [frontendDirectory],
      deny: [
        '.env',
        '.env.*',
        '*.{crt,pem,key,p12,pfx,cer,der}',
        '.npmrc',
        '.yarnrc.yml',
        '**/.git/**',
        '**/.svn/**',
        '**/.hg/**',
        '**/.linkpulse/**',
        '**/secrets/**',
        '**/private/**',
        '**/appsettings*.json',
        '**/aspire.config.json',
        '**/Directory.Build.*',
        '**/global.json'
      ]
    },
    proxy: {
      '/api': {
        target: process.env.SERVICES__SERVER__HTTP__0 || process.env.SERVICES__SERVER__HTTPS__0 || process.env.SERVER_HTTPS || process.env.SERVER_HTTP || 'http://localhost:5000',
        changeOrigin: true
      },
      '/r': {
        target: process.env.SERVICES__SERVER__HTTP__0 || process.env.SERVICES__SERVER__HTTPS__0 || process.env.SERVER_HTTPS || process.env.SERVER_HTTP || 'http://localhost:5000',
        changeOrigin: true
      }
    }
  }
});
