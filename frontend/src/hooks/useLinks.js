import { useEffect, useState } from 'react';
import { api } from '../lib/api.js';

const EMPTY_FILTERS = { busca: '', status: 'all', criadoEm: '', pasta: '', etiqueta: '' };

export function useLinks() {
  const [{ page, filters, revision }, setQuery] = useState({ page: 1, filters: EMPTY_FILTERS, revision: 0 });
  const [pagedData, setPagedData] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);

    const timeoutId = setTimeout(async () => {
      try {
        const normalizedFilters = Object.fromEntries(
          Object.entries(filters).map(([key, value]) => [key, value.trim()])
        );
        const result = await api.obterLinks(page, 10, normalizedFilters, { signal: controller.signal });
        if (controller.signal.aborted) return;

        // Excluir o último item da página deve voltar para uma página existente.
        const lastPage = Math.max(1, result.totalPaginas);
        if (page > lastPage) {
          setQuery((query) => ({ ...query, page: lastPage }));
          return;
        }
        setPagedData(result);
      } catch (err) {
        if (!controller.signal.aborted) setError(err.message || 'Erro ao carregar lista de links.');
      } finally {
        if (!controller.signal.aborted) setLoading(false);
      }
    }, 250);

    return () => {
      clearTimeout(timeoutId);
      controller.abort();
    };
  }, [filters, page, revision]);

  return {
    pagedData, loading, error, page, filters,
    setPage: (nextPage) => setQuery((query) => ({ ...query, page: nextPage })),
    changeFilters: (patch) => setQuery((query) => ({ ...query, page: 1, filters: { ...query.filters, ...patch } })),
    clearFilters: () => setQuery((query) => ({ ...query, page: 1, filters: EMPTY_FILTERS })),
    refresh: () => setQuery((query) => ({ ...query, revision: query.revision + 1 }))
  };
}
