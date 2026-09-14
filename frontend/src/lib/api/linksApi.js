import { API_ROOT, getJson, sendJson, requisitarComTempoLimite, tratarResposta } from './client.js';

const caminhoLink = (slug) => `/links/${encodeURIComponent(slug)}`;

export const linksApi = {
  criarLink: (payload) => sendJson('/links', 'POST', payload),

  obterLinks(pagina = 1, tamanhoPagina = 10, filtros = {}, options = {}) {
    const params = new URLSearchParams({
      pagina: String(pagina),
      tamanhoPagina: String(tamanhoPagina)
    });

    Object.entries(filtros).forEach(([key, value]) => {
      if (value !== undefined && value !== null && value !== '' && value !== 'all') {
        params.set(key, String(value));
      }
    });

    return getJson(`/links?${params}`, options);
  },

  obterEstatisticasLink: (slug, dias = 30, options = {}) =>
    getJson(`${caminhoLink(slug)}/stats?dias=${dias}`, options),

  atualizarMetadadosLink: (slug, pasta, etiquetas, dominioPersonalizado = null) =>
    sendJson(`${caminhoLink(slug)}/metadata`, 'PATCH', {
      pasta: pasta || null,
      etiquetas,
      dominioPersonalizado: dominioPersonalizado || null
    }),

  async baixarLinksCsv() {
    const response = await requisitarComTempoLimite(`${API_ROOT}/links/export.csv`);
    if (!response.ok) await tratarResposta(response);
    return response.blob();
  },

  alternarLink: (slug) => sendJson(`${caminhoLink(slug)}/toggle`, 'PATCH'),

  atualizarExpiracaoLink: (slug, expiraEm) =>
    sendJson(`${caminhoLink(slug)}/expiration`, 'PATCH', { expiraEm }),

  excluirLink: (slug) => sendJson(caminhoLink(slug), 'DELETE'),

  excluirTodosLinks: () => sendJson('/links/clear-all?confirmar=true', 'DELETE')
};
