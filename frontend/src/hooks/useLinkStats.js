import { useEffect, useState } from 'react';
import { api } from '../lib/api.js';

export function useLinkStats(slug, periodDays) {
  const [state, setState] = useState({ stats: null, loading: true, error: null });
  const [revision, setRevision] = useState(0);

  useEffect(() => {
    if (!slug) return;
    const controller = new AbortController();
    setState({ stats: null, loading: true, error: null });

    const load = async () => {
      try {
        const stats = await api.obterEstatisticasLink(slug, periodDays, { signal: controller.signal });
        if (!controller.signal.aborted) setState({ stats, loading: false, error: null });
      } catch (err) {
        if (!controller.signal.aborted) {
          setState({ stats: null, loading: false, error: err.message || 'Erro ao carregar analíticas do link.' });
        }
      }
    };

    load();
    return () => controller.abort();
  }, [slug, periodDays, revision]);

  return { ...state, refresh: () => setRevision((value) => value + 1) };
}
