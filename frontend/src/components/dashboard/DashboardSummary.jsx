import React from 'react';
import { Download, Trash2 } from 'lucide-react';
import { Button } from '../Button.jsx';

export const DashboardSummary = ({ items, totalItems, onExport, onClear, busy }) => {
  const totalClicks = items.reduce((total, item) => total + item.totalCliques, 0);
  const activeCount = items.filter((item) => item.ativo).length;

  return (
    <div className="dashboard-summary">
      <div className="dashboard-summary__metrics">
        <span><strong>{totalItems}</strong> links</span>
        <span className="dashboard-summary__separator">·</span>
        <span><strong className="dashboard-summary__clicks">{totalClicks > 9999 ? '+9999' : totalClicks}</strong> cliques nesta página</span>
        <span className="dashboard-summary__separator">·</span>
        <span><strong className="dashboard-summary__active">{activeCount}</strong> ativos</span>
      </div>

      {items.length > 0 && (
        <div className="dashboard-summary__actions">
          <Button variant="secondary" size="sm" onClick={onExport} icon={<Download size={14} />}>
            Exportar CSV
          </Button>
          <Button
            variant="danger"
            size="sm"
            onClick={onClear}
            disabled={busy}
            icon={<Trash2 size={14} />}
            title="Excluir todo o histórico"
          >
            Limpar Histórico
          </Button>
        </div>
      )}
    </div>
  );
};
