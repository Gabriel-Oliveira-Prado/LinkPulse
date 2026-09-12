import React from 'react';
import { FilterX, Search } from 'lucide-react';
import { Button } from '../Button.jsx';
import { Input } from '../Input.jsx';

export const DashboardFilters = ({
  searchQuery,
  statusFilter,
  dateFilter,
  folderFilter,
  tagFilter,
  onSearchChange,
  onStatusChange,
  onDateChange,
  onFolderChange,
  onTagChange,
  onClear
}) => {
  const hasFilters = searchQuery || statusFilter !== 'all' || dateFilter || folderFilter || tagFilter;

  return (
    <div className="filter-bar">
      <div className="filter-item-search">
        <Input
          placeholder="Buscar por slug ou URL..."
          value={searchQuery}
          onChange={(event) => onSearchChange(event.target.value)}
          icon={<Search size={16} />}
          tabIndex={5}
          style={{ padding: 'var(--space-2) var(--space-3) var(--space-2) 36px', fontSize: '0.825rem', width: '100%' }}
        />
      </div>

      <div className="filter-item-select">
        <select
          className="dashboard-filter-control"
          value={statusFilter}
          onChange={(event) => onStatusChange(event.target.value)}
          tabIndex={6}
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
          value={dateFilter}
          onChange={(event) => onDateChange(event.target.value)}
          tabIndex={7}
          title="Filtrar por data de criação"
        />
      </div>

      <div className="filter-item-folder">
        <Input
          placeholder="Filtrar por pasta..."
          value={folderFilter}
          onChange={(event) => onFolderChange(event.target.value)}
          style={{ padding: 'var(--space-2) var(--space-3)', fontSize: '0.825rem' }}
        />
      </div>

      <div className="filter-item-tag">
        <Input
          placeholder="Filtrar por etiqueta..."
          value={tagFilter}
          onChange={(event) => onTagChange(event.target.value)}
          style={{ padding: 'var(--space-2) var(--space-3)', fontSize: '0.825rem' }}
        />
      </div>

      {hasFilters && (
        <Button
          variant="ghost"
          size="sm"
          onClick={onClear}
          tabIndex={8}
          title="Limpar todos os filtros"
          icon={<FilterX size={14} />}
        >
          Limpar filtros
        </Button>
      )}
    </div>
  );
};
