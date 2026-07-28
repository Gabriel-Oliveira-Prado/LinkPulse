// Script para gerar os prints reais do app rodando localmente.
//
// Por quê isso existe: as telas do LinkPulse são uma SPA React que só faz
// sentido renderizada com o backend (.NET + Redis) rodando de verdade. Isso
// não pode ser gerado por uma IA sem executar o app — por isso este script:
// ele abre um navegador de verdade, usa o app como uma pessoa usaria, e
// salva os prints em docs/screenshots/.
//
// Como usar:
//   1. Rode o app:  dotnet run --project LinkPulse.AppHost
//   2. Confira no Aspire Dashboard a porta HTTP do "webfrontend" (ex.: http://localhost:5173)
//   3. Na pasta frontend/:  npm install -D playwright && npx playwright install chromium
//   4. Rode:  node docs/screenshots/capture.mjs http://localhost:5173
//
// (se o argumento de URL for omitido, usa http://localhost:5173 como padrão)

import { chromium } from 'playwright';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const baseUrl = process.argv[2] || 'http://localhost:5173';
const outDir = path.dirname(fileURLToPath(import.meta.url));

const sampleLinks = [
  'https://github.com/Gabriel-Oliveira-Prado',
  'https://learn.microsoft.com/dotnet/aspire/',
  'https://react.dev/learn'
];

async function run() {
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: 1280, height: 800 } });

  console.log(`Abrindo ${baseUrl} ...`);
  await page.goto(baseUrl, { waitUntil: 'networkidle' });

  // Cria alguns links de exemplo para as telas não aparecerem vazias
  for (const url of sampleLinks) {
    await page.fill('input[placeholder="Cole a URL completa aqui"]', url);
    await page.click('button:has-text("Encurtar")');
    await page.waitForTimeout(600);
  }

  await page.waitForTimeout(400);
  await page.screenshot({ path: path.join(outDir, 'home.png') });
  console.log('✓ home.png');

  await page.click('button:has-text("Meus links")');
  await page.waitForTimeout(600);
  await page.screenshot({ path: path.join(outDir, 'dashboard.png') });
  console.log('✓ dashboard.png');

  const firstAnalyticsButton = page.locator('button[title="Ver Analíticas de Cliques"]').first();
  if (await firstAnalyticsButton.count() > 0) {
    await firstAnalyticsButton.click();
    await page.waitForTimeout(700);
    await page.screenshot({ path: path.join(outDir, 'stats.png') });
    console.log('✓ stats.png');
  } else {
    console.warn('Não encontrei nenhum link para abrir a tela de Analíticas — pulei stats.png');
  }

  // Tela de erro: acessa um slug que não existe
  await page.goto(`${baseUrl}/r/este-slug-nao-existe`, { waitUntil: 'networkidle' });
  await page.screenshot({ path: path.join(outDir, 'link-not-found-live.png') });
  console.log('✓ link-not-found-live.png');

  await browser.close();
  console.log('\nPronto! Prints salvos em docs/screenshots/.');
}

run().catch((err) => {
  console.error('Falha ao capturar prints:', err.message);
  console.error('Confira se o app está rodando e se a URL passada está correta.');
  process.exit(1);
});
