import React from 'react';
import { FilterX, Search } from 'lucide-react';
import { Button } from '../Button.jsx';
import { Input } from '../Input.jsx';

export const DashboardFilters = ({ filters, onChange, onClear }) => {
  const { busca, status, criadoEm, pasta, etiqueta } = filters;
  const hasFilters = busca || status !== 'all' || criadoEm || pasta || etiqueta;

  return (
    <div className="filter-bar">
      <div className="filter-item-search">
        <Input
          placeholder="Buscar por slug ou URL..."
          value={busca}
          onChange={(event) => onChange({ busca: event.target.value })}
          icon={<Search size={16} />}
          style={{ padding: 'var(--space-2) var(--space-3) var(--space-2) 36px', fontSize: '0.825rem', width: '100%' }}
        />
      </div>

      <div className="filter-item-select">
        <select
          className="dashboard-filter-control"
            value={status}
            onChange={(event) => onChange({ status: event.target.value })}
          title="Filtrar por status"
        >
          <option value="all">Todos os status</option>
          <option value="active">🟢 Ativos</option>
          <option value="inactive">⚪ Inativos</option>
          <option value="expired">🔴 Expirados</option>
        </select>
      </div>

      <div className="filter-item-date">
        <span className="dashboard-filter-label">Criado em:</span>
        <input
          className="dashboard-filter-control"
          type="date"
          value={criadoEm}
          onChange={(event) => onChange({ criadoEm: event.target.value })}
          title="Filtrar por data de criação"
        />
      </div>

      <div className="filter-item-folder">
        <Input
          placeholder="Filtrar por pasta..."
          value={pasta}
          onChange={(event) => onChange({ pasta: event.target.value })}
          style={{ padding: 'var(--space-2) var(--space-3)', fontSize: '0.825rem' }}
        />
      </div>

      <div className="filter-item-tag">
        <Input
          placeholder="Filtrar por etiqueta..."
          value={etiqueta}
          onChange={(event) => onChange({ etiqueta: event.target.value })}
          style={{ padding: 'var(--space-2) var(--space-3)', fontSize: '0.825rem' }}
        />
      </div>

      {hasFilters && (
        <Button
          variant="ghost"
          size="sm"
          onClick={onClear}
          title="Limpar todos os filtros"
          icon={<FilterX size={14} />}
        >
          Limpar filtros
        </Button>
      )}
    </div>
  );
};
