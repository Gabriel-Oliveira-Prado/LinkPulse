import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const sensitiveDirectories = new Set([
  '.git', '.svn', '.hg', '.idea', '.vscode', '.vs', '.linkpulse',
  'bin', 'obj', 'node_modules', 'secrets', 'private', 'backup', 'backups'
]);

const sensitiveFileNames = new Set([
  'aspire.config.json', 'directory.build.props', 'directory.build.targets',
  'global.json', 'web.config', 'secrets.json', '.npmrc', '.yarnrc.yml'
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

  // O modo de desenvolvimento do Vite precisa servir os pacotes otimizados e
  // o próprio cliente. Somente esses dois prefixos de node_modules são liberados.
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

function sensitivePathGuard() {
  return {
    name: 'linkpulse-sensitive-path-guard',
    configureServer(server) {
      server.middlewares.use((request, response, next) => {
        if (!isSensitiveRequest(request.url)) {
          next();
          return;
        }

        response.statusCode = 404;
        response.setHeader('Cache-Control', 'no-store');
        response.end();
      });
    }
  };
}

export default defineConfig({
  plugins: [sensitivePathGuard(), react()],
  server: {
    fs: {
      strict: true,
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
