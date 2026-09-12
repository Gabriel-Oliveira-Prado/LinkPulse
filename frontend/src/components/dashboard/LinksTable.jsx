import React from 'react';
import {
  BarChart2,
  Check,
  Clock,
  Copy,
  ExternalLink,
  Eye,
  FolderPen,
  Power,
  QrCode,
  RotateCcw,
  Trash2
} from 'lucide-react';
import { Badge } from '../Badge.jsx';
import { Button } from '../Button.jsx';
import { obterUrlCurta } from '../../lib/linkUrls.js';

export const LinksTable = ({
  items,
  copiedId,
  page,
  pagination,
  onCopy,
  onOpenQrCode,
  onSelectStats,
  onShowTotalClicks,
  onUpdateExpiration,
  onToggle,
  onEditMetadata,
  onDelete,
  onPageChange
}) => (
  <div className="links-table-wrapper">
    <table className="links-table">
      <thead>
        <tr>
          <th style={{ width: '20%' }}>Link curto</th>
          <th style={{ width: '32%' }}>URL original</th>
          <th style={{ width: '12%' }}>Status</th>
          <th style={{ textAlign: 'center', width: '10%' }}>Cliques</th>
          <th style={{ width: '11%' }}>Criado em</th>
          <th style={{ textAlign: 'right', width: '15%' }}></th>
        </tr>
      </thead>
      <tbody>
        {items.map((item, index) => {
          const shortUrl = obterUrlCurta(item);
          const isExpired = item.expiraEm && new Date(item.expiraEm) <= new Date();
          const tabBase = 11 + index * 9;

          return (
            <tr key={item.id}>
              <td>
                <a
                  className="links-table__short-url"
                  href={shortUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  tabIndex={tabBase}
                >
                  {item.dominioPersonalizado ? `${item.dominioPersonalizado}/${item.codigo}` : `/r/${item.codigo}`}
                  <ExternalLink size={12} />
                </a>
              </td>

              <td className="links-table__original-cell">
                <div className="links-table__original-url" title={item.urlOriginal}>
                  {item.urlOriginal}
                </div>
                {(item.pasta || item.etiquetas?.length > 0) && (
                  <div className="link-metadata">
                    {item.pasta && <span>📁 {item.pasta}</span>}
                    {item.dominioPersonalizado && <span>🌐 {item.dominioPersonalizado}</span>}
                    {item.etiquetas?.map((tag) => <span key={tag}>#{tag}</span>)}
                  </div>
                )}
              </td>

              <td>
                {isExpired ? (
                  <Badge variant="expired">Expirado</Badge>
                ) : item.ativo ? (
                  <Badge variant="active">Ativo</Badge>
                ) : (
                  <Badge variant="inactive">Inativo</Badge>
                )}
              </td>

              <td className="links-table__clicks">
                {item.totalCliques > 9999 ? (
                  <span className="links-table__clicks-overflow">
                    <span>+9999</span>
                    <button
                      className="links-table__icon-button"
                      type="button"
                      onClick={() => onShowTotalClicks(item.totalCliques)}
                      tabIndex={tabBase + 1}
                      title="Visualizar quantidade exata de cliques"
                    >
                      <Eye size={15} />
                    </button>
                  </span>
                ) : (
                  item.totalCliques.toLocaleString('pt-BR')
                )}
              </td>

              <td className="links-table__date">
                {new Date(item.criadoEm).toLocaleDateString('pt-BR')}
              </td>

              <td className="links-table__actions-cell">
                <div className="links-table__actions">
                  <Button
                    variant="ghost"
                    size="sm"
                    onClick={() => onCopy(shortUrl, item.id)}
                    tabIndex={tabBase + 2}
                    title="Copiar URL curta"
                    icon={copiedId === item.id ? <Check size={14} style={{ color: 'var(--color-success)' }} /> : <Copy size={14} />}
                    style={{ padding: '4px 8px' }}
                  />
                  <Button
                    variant="ghost"
                    size="sm"
                    onClick={() => onOpenQrCode(item)}
                    tabIndex={tabBase + 3}
                    icon={<QrCode size={14} />}
                    title="Exibir ou baixar QR Code"
                    style={{ padding: '4px 8px' }}
                  />
                  <Button
                    variant="secondary"
                    size="sm"
                    onClick={() => onSelectStats(item.codigo)}
                    tabIndex={tabBase + 4}
                    icon={<BarChart2 size={14} />}
                    title="Ver análises de cliques"
                    style={{ padding: '4px 8px' }}
                  />
                  {isExpired ? (
                    <Button
                      variant="secondary"
                      size="sm"
                      onClick={() => onUpdateExpiration(item.codigo, true, item.expiraEm)}
                      tabIndex={tabBase + 5}
                      icon={<RotateCcw size={14} style={{ color: 'var(--color-success)' }} />}
                      title="Reativar link expirado e definir nova validade"
                      style={{ padding: '4px 8px' }}
                    />
                  ) : (
                    <>
                      <Button
                        variant={item.ativo ? 'ghost' : 'secondary'}
                        size="sm"
                        onClick={() => onToggle(item.codigo, item.ativo)}
                        tabIndex={tabBase + 5}
                        icon={<Power size={14} style={{ color: item.ativo ? 'var(--color-text-muted)' : 'var(--color-success)' }} />}
                        title={item.ativo ? 'Desativar link' : 'Ativar link'}
                        style={{ padding: '4px 8px' }}
                      />
                      <Button
                        variant="ghost"
                        size="sm"
                        onClick={() => onUpdateExpiration(item.codigo, false, item.expiraEm)}
                        tabIndex={tabBase + 6}
                        icon={<Clock size={14} />}
                        title="Editar validade deste link"
                        style={{ padding: '4px 8px' }}
                      />
                    </>
                  )}
                  <Button
                    variant="ghost"
                    size="sm"
                    onClick={() => onEditMetadata(item)}
                    tabIndex={tabBase + 7}
                    icon={<FolderPen size={14} />}
                    title="Editar pasta e etiquetas"
                    style={{ padding: '4px 8px' }}
                  />
                  <Button
                    variant="danger"
                    size="sm"
                    onClick={() => onDelete(item.codigo)}
                    tabIndex={tabBase + 8}
                    icon={<Trash2 size={14} />}
                    title="Excluir link do histórico"
                    style={{ padding: '4px 8px' }}
                  />
                </div>
              </td>
            </tr>
          );
        })}
      </tbody>
    </table>

    {pagination && pagination.totalPaginas > 1 && (
      <div className="dashboard-pagination">
        <span>
          Página {pagination.pagina} de {pagination.totalPaginas} ({pagination.totalItens} links)
        </span>
        <div className="dashboard-pagination__actions">
          <Button
            variant="secondary"
            size="sm"
            disabled={page <= 1}
            onClick={() => onPageChange(page - 1)}
            tabIndex={100}
          >
            Anterior
          </Button>
          <Button
            variant="secondary"
            size="sm"
            disabled={page >= pagination.totalPaginas}
            onClick={() => onPageChange(page + 1)}
            tabIndex={101}
          >
            Próxima
          </Button>
        </div>
      </div>
    )}
  </div>
);
