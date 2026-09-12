import { authApi } from './api/authApi.js';
import { linksApi } from './api/linksApi.js';

/*
 * Fachada pública da API.
 * As telas continuam importando somente este arquivo, enquanto as operações
 * ficam agrupadas por assunto dentro de lib/api.
 */
export const api = {
  ...authApi,
  ...linksApi
};
