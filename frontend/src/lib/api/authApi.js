import {
  API_ROOT,
  atualizarTokenCsrf,
  cabecalhosSeguranca,
  requisitarComTempoLimite,
  tratarResposta
} from './client.js';

export const authApi = {
  async inicializarSeguranca() {
    await atualizarTokenCsrf();
  },

  async obterSessao() {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/session`);
    return tratarResposta(response);
  },

  async garantirSessao() {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/session`, {
      method: 'POST',
      headers: await cabecalhosSeguranca()
    });
    await tratarResposta(response);
    await atualizarTokenCsrf();
  },

  async cadastrar(email, senha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/register`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email, senha })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async entrar(email, senha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/login`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email, senha })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async solicitarRedefinicaoSenha(email) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/forgot-password`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email })
    });
    return tratarResposta(response, false);
  },

  async redefinirSenha(token, novaSenha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/reset-password`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ token, novaSenha })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async recuperarConta(email, codigoRecuperacao, novaSenha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/recover`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email, codigoRecuperacao, novaSenha })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async alterarSenha(senhaAtual, novaSenha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/change-password`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ senhaAtual, novaSenha })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async revogarSessoes() {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/revoke-sessions`, {
      method: 'POST',
      headers: await cabecalhosSeguranca()
    });
    const result = await tratarResposta(response);
    await atualizarTokenCsrf();
    return result;
  },

  async excluirConta(senha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/account`, {
      method: 'DELETE',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ senha, confirmar: true })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async sair() {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/logout`, {
      method: 'POST',
      headers: await cabecalhosSeguranca()
    });
    const result = await tratarResposta(response);
    await atualizarTokenCsrf();
    return result;
  }
};
