import { atualizarTokenCsrf, getJson, sendJson } from './client.js';

// Toda troca de identidade renova o token CSRF depois de receber o novo cookie.
async function alterarSessao(path, body, { method = 'POST', notificarNaoAutorizado = false } = {}) {
  const result = await sendJson(`/auth${path}`, method, body, { notificarNaoAutorizado });
  await atualizarTokenCsrf();
  return result;
}

export const authApi = {
  inicializarSeguranca: atualizarTokenCsrf,

  obterSessao: () => getJson('/auth/session'),

  garantirSessao: () => alterarSessao('/session', undefined, { notificarNaoAutorizado: true }),

  cadastrar: (email, senha) => alterarSessao('/register', { email, senha }),

  entrar: (email, senha) => alterarSessao('/login', { email, senha }),

  solicitarRedefinicaoSenha: (email) =>
    sendJson('/auth/forgot-password', 'POST', { email }, { notificarNaoAutorizado: false }),

  redefinirSenha: (token, novaSenha) => alterarSessao('/reset-password', { token, novaSenha }),

  recuperarConta: (email, codigoRecuperacao, novaSenha) =>
    alterarSessao('/recover', { email, codigoRecuperacao, novaSenha }),

  alterarSenha: (senhaAtual, novaSenha) => alterarSessao('/change-password', { senhaAtual, novaSenha }),

  revogarSessoes: () => alterarSessao('/revoke-sessions', undefined, { notificarNaoAutorizado: true }),

  excluirConta: (senha) => alterarSessao('/account', { senha, confirmar: true }, { method: 'DELETE' }),

  sair: () => alterarSessao('/logout', undefined, { notificarNaoAutorizado: true })
};
