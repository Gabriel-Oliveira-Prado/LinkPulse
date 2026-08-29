import React, { useCallback, useEffect, useState } from 'react';
import { ExternalLink, Copy, Check, BarChart2, Trash2, Search, Eye, Power, RotateCcw, Clock, FilterX, Download, FolderPen, QrCode } from 'lucide-react';
import Swal from 'sweetalert2';
import { api } from '../lib/api.js';
import { Button } from '../components/Button.jsx';
import { Input } from '../components/Input.jsx';
import { Card } from '../components/Card.jsx';
import { Badge } from '../components/Badge.jsx';
import { EmptyState } from '../components/EmptyState.jsx';
import { PulseLoader } from '../components/PulseLoader.jsx';
import { QrCodeDialog } from '../components/QrCodeDialog.jsx';
import { getShortUrl } from '../lib/linkUrls.js';
import { showConfirm, showAlert, showToast } from '../lib/swal.js';

export const Dashboard = ({ onSelectStats }) => {
  const [pagedData, setPagedData] = useState(null);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState(null);
  const [searchQuery, setSearchQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');
  const [dateFilter, setDateFilter] = useState('');
  const [folderFilter, setFolderFilter] = useState('');
  const [tagFilter, setTagFilter] = useState('');
  const [copiedId, setCopiedId] = useState(null);
  const [qrLink, setQrLink] = useState(null);

  const fetchLinks = useCallback(async (targetPage) => {
    try {
      setLoading(true);
      setError(null);
      const res = await api.getLinks(targetPage, 10, {
        search: searchQuery.trim(),
        status: statusFilter,
        folder: folderFilter.trim(),
        tag: tagFilter.trim(),
        createdOn: dateFilter
      });
      setPagedData(res);
    } catch (err) {
      setError(err.message || 'Erro ao carregar lista de links.');
    } finally {
      setLoading(false);
    }
  }, [dateFilter, folderFilter, searchQuery, statusFilter, tagFilter]);

  useEffect(() => {
    const timeoutId = setTimeout(() => fetchLinks(page), 250);
    return () => clearTimeout(timeoutId);
  }, [fetchLinks, page]);

  useEffect(() => {
    setPage(1);
  }, [dateFilter, folderFilter, searchQuery, statusFilter, tagFilter]);

  const handleToggleActive = async (slug, currentStatus) => {
    const actionName = currentStatus ? 'desativar' : 'ativar';
    const res = await showConfirm({
      title: `${currentStatus ? 'Desativar' : 'Ativar'} Link`,
      text: `Deseja realmente ${actionName} o link /r/${slug}?`,
      confirmButtonText: `Sim, ${actionName}`,
      cancelButtonText: 'Cancelar',
      isDanger: currentStatus
    });

    if (!res.isConfirmed) return;

    setPagedData((prev) => {
      if (!prev) return prev;
      return {
        ...prev,
        items: prev.items.map((it) => (it.slug === slug ? { ...it, isActive: !it.isActive } : it))
      };
    });

    try {
      await api.toggleLink(slug);
      showToast({ title: `Link ${currentStatus ? 'desativado' : 'ativado'} com sucesso!`, icon: 'success' });
      fetchLinks(page);
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || 'Falha ao alterar status.', icon: 'error' });
      fetchLinks(page);
    }
  };

  const handleUpdateExpiration = async (slug, isExpired, currentExpiresAt) => {
    let defaultDatetime = '';
    if (currentExpiresAt) {
      const dt = new Date(currentExpiresAt);
      dt.setMinutes(dt.getMinutes() - dt.getTimezoneOffset());
      defaultDatetime = dt.toISOString().slice(0, 16);
    }

    const { value: selectedDatetime, isConfirmed } = await Swal.fire({
      title: isExpired ? 'Reativar Link Expirado' : 'Editar Validade do Link',
      html: `
        <div style="text-align: left; margin-top: 10px; display: flex; flex-direction: column; gap: 8px;">
          <label style="font-size: 0.85rem; font-weight: 600; color: var(--color-text-primary, #333);">Selecione a Data e Hora de Expiração:</label>
          <input type="datetime-local" id="swal-expires-at" class="swal2-input" style="margin: 0; width: 100%; box-sizing: border-box;" value="${defaultDatetime}" />
          <span style="font-size: 0.78rem; color: #666; margin-top: 4px;">Deixe o campo em branco se desejar que o link seja permanente (sem expiração).</span>
        </div>
      `,
      focusConfirm: false,
      showCancelButton: true,
      confirmButtonText: 'Salvar Validade',
      cancelButtonText: 'Cancelar',
      confirmButtonColor: '#1E3A5F',
      preConfirm: () => {
        const inputVal = document.getElementById('swal-expires-at').value;
        if (!inputVal) return null;
        const selectedDate = new Date(inputVal);
        if (isNaN(selectedDate.getTime())) {
          Swal.showValidationMessage('Por favor, informe uma data e hora válidas.');
          return false;
        }
        if (selectedDate <= new Date()) {
          Swal.showValidationMessage('A data de expiração deve ser no futuro.');
          return false;
        }
        return selectedDate.toISOString();
      }
    });

    if (!isConfirmed) return;

    const newExpiresAt = selectedDatetime;

    setPagedData((prev) => {
      if (!prev) return prev;
      return {
        ...prev,
        items: prev.items.map((it) => (it.slug === slug ? { ...it, expiresAt: newExpiresAt, isActive: true } : it))
      };
    });

    try {
      await api.updateLinkExpiration(slug, newExpiresAt);
      showToast({ title: isExpired ? 'Link reativado com sucesso!' : 'Validade do link atualizada!', icon: 'success' });
      fetchLinks(page);
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || 'Falha ao atualizar validade.', icon: 'error' });
      fetchLinks(page);
    }
  };

  const handleDeleteOne = async (slug) => {
    const res = await showConfirm({
      title: 'Excluir Link do Histórico',
      text: `Deseja realmente apagar o link /r/${slug} permanentemente?`,
      confirmButtonText: 'Sim, excluir',
      cancelButtonText: 'Cancelar',
      isDanger: true
    });

    if (!res.isConfirmed) return;

    setPagedData((prev) => {
      if (!prev) return prev;
      const newItems = prev.items.filter((item) => item.slug !== slug);
      return {
        ...prev,
        items: newItems,
        totalCount: Math.max(0, prev.totalCount - 1)
      };
    });

    try {
      await api.deleteLink(slug);
      showToast({ title: 'Link excluído com sucesso!', icon: 'success' });
      fetchLinks(page);
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || 'Falha ao excluir link.', icon: 'error' });
      fetchLinks(page);
    }
  };

  const handleClearAll = async () => {
    const res = await showConfirm({
      title: 'Limpar todo o histórico',
      text: 'Tem certeza que deseja apagar TODOS os links encurtados? Esta ação é irreversível.',
      confirmButtonText: 'Sim, apagar tudo',
      cancelButtonText: 'Cancelar',
      isDanger: true
    });

    if (!res.isConfirmed) return;

    setPagedData({
      items: [],
      totalCount: 0,
      page: 1,
      pageSize: 10,
      totalPages: 1
    });

    try {
      await api.clearAllLinks();
      showToast({ title: 'Histórico totalmente limpo!', icon: 'success' });
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || 'Falha ao limpar histórico.', icon: 'error' });
      fetchLinks(1);
    }
  };

  const copyToClipboard = async (url, id) => {
    try {
      await navigator.clipboard.writeText(url);
      setCopiedId(id);
      showToast({ title: 'Copiado para a área de transferência', icon: 'success' });
      setTimeout(() => setCopiedId(null), 2000);
    } catch {
      showToast({ title: 'Não foi possível copiar automaticamente', icon: 'error' });
    }
  };

  const showFullClicksModal = (clicks) => {
    showAlert({
      title: 'Total de Cliques',
      text: `${clicks.toLocaleString('pt-BR')} cliques no total`,
      icon: 'info'
    });
  };

  const handleEditMetadata = async (item) => {
    const result = await Swal.fire({
      title: 'Organizar link',
      html: `
        <div class="swal-form-grid">
          <label for="swal-folder">Pasta</label>
          <input id="swal-folder" class="swal2-input" maxlength="80" placeholder="Ex.: Campanhas" />
          <label for="swal-tags">Etiquetas</label>
          <input id="swal-tags" class="swal2-input" placeholder="social, lançamento" />
          <small>Separe por vírgulas. Máximo de 8 etiquetas.</small>
          <label for="swal-custom-domain">Domínio personalizado</label>
          <input id="swal-custom-domain" class="swal2-input" maxlength="253" placeholder="go.seudominio.com" />
          <small>O domínio precisa estar autorizado no servidor e com DNS/TLS configurado.</small>
        </div>
      `,
      didOpen: () => {
        document.getElementById('swal-folder').value = item.folder || '';
        document.getElementById('swal-tags').value = (item.tags || []).join(', ');
        document.getElementById('swal-custom-domain').value = item.customDomain || '';
      },
      showCancelButton: true,
      confirmButtonText: 'Salvar',
      cancelButtonText: 'Cancelar',
      focusConfirm: false,
      preConfirm: () => ({
        folder: document.getElementById('swal-folder').value.trim(),
        tags: document.getElementById('swal-tags').value.split(',').map((tag) => tag.trim()).filter(Boolean),
        customDomain: document.getElementById('swal-custom-domain').value.trim()
      })
    });
    if (!result.isConfirmed) return;

    try {
      await api.updateLinkMetadata(item.slug, result.value.folder, result.value.tags, result.value.customDomain);
      showToast({ title: 'Organização atualizada!', icon: 'success' });
      fetchLinks(page);
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || 'Falha ao organizar o link.', icon: 'error' });
    }
  };

  const handleExportCsv = async () => {
    try {
      const blob = await api.downloadLinksCsv();
      const url = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = `linkpulse-${new Date().toISOString().slice(0, 10)}.csv`;
      document.body.appendChild(anchor);
      anchor.click();
      anchor.remove();
      URL.revokeObjectURL(url);
      showToast({ title: 'Relatório CSV exportado!', icon: 'success' });
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || 'Falha ao exportar o relatório.', icon: 'error' });
    }
  };

  const items = pagedData?.items || [];
  const filteredItems = items;

  const totalClicksAll = items.reduce((acc, curr) => acc + curr.totalClicks, 0);
  const activeCount = items.filter((l) => l.isActive).length;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-6)', width: '100%' }}>
      <div
        style={{
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          gap: 'var(--space-4)',
          flexWrap: 'wrap',
          fontFamily: 'var(--font-mono)',
          fontSize: '0.85rem',
          color: 'var(--color-text-secondary)',
          padding: 'var(--space-1) 0'
        }}
      >
        <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-3)', flexWrap: 'wrap' }}>
          <span><strong style={{ color: 'var(--color-text-primary)' }}>{pagedData?.totalCount || 0}</strong> links</span>
          <span style={{ color: 'var(--color-border)' }}>·</span>
          <span><strong style={{ color: 'var(--color-accent)' }}>{totalClicksAll > 9999 ? '+9999' : totalClicksAll}</strong> cliques nesta página</span>
          <span style={{ color: 'var(--color-border)' }}>·</span>
          <span><strong style={{ color: 'var(--color-success)' }}>{activeCount}</strong> ativos</span>
        </div>

        {items.length > 0 && (
          <div style={{ display: 'flex', gap: 'var(--space-2)', flexWrap: 'wrap' }}>
            <Button variant="secondary" size="sm" onClick={handleExportCsv} icon={<Download size={14} />}>
              Exportar CSV
            </Button>
            <Button
              variant="danger"
              size="sm"
              onClick={handleClearAll}
              icon={<Trash2 size={14} />}
              tabIndex={10}
              title="Excluir todo o histórico"
            >
              Limpar Histórico
            </Button>
          </div>
        )}
      </div>

      <Card>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-3)', width: '100%', marginBottom: 'var(--space-4)' }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 'var(--space-4)', flexWrap: 'wrap' }}>
            <h3 style={{ fontSize: '1.1rem', fontWeight: 700, color: 'var(--color-text-primary)' }}>
              Meus Links Encurtados
            </h3>

            <div className="filter-bar">
              <div className="filter-item-search">
                <Input
                  placeholder="Buscar por slug ou URL..."
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  icon={<Search size={16} />}
                  tabIndex={5}
                  style={{ padding: 'var(--space-2) var(--space-3) var(--space-2) 36px', fontSize: '0.825rem', width: '100%' }}
                />
              </div>

              <div className="filter-item-select">
                <select
                  value={statusFilter}
                  onChange={(e) => setStatusFilter(e.target.value)}
                  tabIndex={6}
                  title="Filtrar por Status"
                  style={{
                    width: '100%',
                    backgroundColor: 'var(--color-bg)',
                    border: '1px solid var(--color-border)',
                    borderRadius: 'var(--radius-main)',
                    padding: 'var(--space-2) var(--space-3)',
                    color: 'var(--color-text-primary)',
                    fontSize: '0.825rem',
                    fontFamily: 'var(--font-sans)',
                    outline: 'none',
                    cursor: 'pointer'
                  }}
                >
                  <option value="all">Todos os Status</option>
                  <option value="active">🟢 Ativos</option>
                  <option value="inactive">⚪ Inativos</option>
                  <option value="expired">🔴 Expirados</option>
                </select>
              </div>

              <div className="filter-item-date">
                <span style={{ fontSize: '0.8rem', color: 'var(--color-text-secondary)', fontWeight: 600, whiteSpace: 'nowrap' }}>
                  Criado em:
                </span>
                <input
                  type="date"
                  value={dateFilter}
                  onChange={(e) => setDateFilter(e.target.value)}
                  tabIndex={7}
                  title="Filtrar por data de criação (Criado em)"
                  style={{
                    width: '100%',
                    backgroundColor: 'var(--color-bg)',
                    border: '1px solid var(--color-border)',
                    borderRadius: 'var(--radius-main)',
                    padding: 'var(--space-2) var(--space-3)',
                    color: 'var(--color-text-primary)',
                    fontSize: '0.825rem',
                    fontFamily: 'var(--font-sans)',
                    outline: 'none',
                    cursor: 'pointer'
                  }}
                />
              </div>

              <div className="filter-item-folder">
                <Input
                  placeholder="Filtrar por pasta..."
                  value={folderFilter}
                  onChange={(e) => setFolderFilter(e.target.value)}
                  style={{ padding: 'var(--space-2) var(--space-3)', fontSize: '0.825rem' }}
                />
              </div>

              <div className="filter-item-tag">
                <Input
                  placeholder="Filtrar por etiqueta..."
                  value={tagFilter}
                  onChange={(e) => setTagFilter(e.target.value)}
                  style={{ padding: 'var(--space-2) var(--space-3)', fontSize: '0.825rem' }}
                />
              </div>

              {(searchQuery || statusFilter !== 'all' || dateFilter || folderFilter || tagFilter) && (
                <Button
                  variant="ghost"
                  size="sm"
                  onClick={() => { setSearchQuery(''); setStatusFilter('all'); setDateFilter(''); setFolderFilter(''); setTagFilter(''); }}
                  tabIndex={8}
                  title="Limpar todos os filtros"
                  icon={<FilterX size={14} />}
                >
                  Limpar Filtros
                </Button>
              )}
            </div>
          </div>
        </div>

        {error && (
          <div style={{ padding: 'var(--space-3)', marginBottom: 'var(--space-4)', borderRadius: 'var(--radius-main)', backgroundColor: 'var(--color-danger-bg)', border: '1px solid var(--color-danger-border)', color: 'var(--color-danger)', fontSize: '0.875rem' }}>
            {error}
          </div>
        )}

        {loading && !pagedData ? (
          <PulseLoader label="Carregando seus links..." />
        ) : filteredItems.length === 0 ? (
          <EmptyState
            title="Nenhum link encontrado"
            description="Nenhum link corresponde aos filtros selecionados. Clique em 'Limpar Filtros' ou 'Novo link' no menu para encurtar!"
          />
        ) : (
          <div style={{ overflowX: 'auto' }}>
            <table style={{ width: '100%', borderCollapse: 'collapse', textAlign: 'left', fontSize: '0.875rem' }}>
              <thead>
                <tr style={{ borderBottom: '1px solid var(--color-border)', color: 'var(--color-text-secondary)', fontSize: '0.75rem', textTransform: 'uppercase', letterSpacing: '0.05em' }}>
                  <th style={{ padding: 'var(--space-3) var(--space-2)', width: '20%' }}>Link Curto</th>
                  <th style={{ padding: 'var(--space-3) var(--space-2)', width: '32%' }}>URL Original</th>
                  <th style={{ padding: 'var(--space-3) var(--space-2)', width: '12%' }}>Status</th>
                  <th style={{ padding: 'var(--space-3) var(--space-2)', textAlign: 'center', width: '10%' }}>Cliques</th>
                  <th style={{ padding: 'var(--space-3) var(--space-2)', width: '11%' }}>Criado em</th>
                  <th style={{ padding: 'var(--space-3) var(--space-2)', textAlign: 'right', width: '15%' }}></th>
                </tr>
              </thead>
              <tbody>
                {filteredItems.map((item, index) => {
                  const shortUrl = getShortUrl(item);
                  const isExpired = item.expiresAt && new Date(item.expiresAt) <= new Date();
                  const tabBase = 11 + index * 9;

                  return (
                    <tr
                      key={item.id}
                      style={{
                        borderBottom: '1px solid var(--color-border)',
                        transition: 'background-color 0.15s ease'
                      }}
                    >
                      <td style={{ padding: 'var(--space-3) var(--space-2)' }}>
                        <a
                          href={shortUrl}
                          target="_blank"
                          rel="noopener noreferrer"
                          tabIndex={tabBase}
                          style={{ fontFamily: 'var(--font-mono)', fontWeight: 700, color: 'var(--color-accent)', textDecoration: 'none', display: 'inline-flex', alignItems: 'center', gap: '4px' }}
                        >
                          {item.customDomain ? `${item.customDomain}/${item.slug}` : `/r/${item.slug}`}
                          <ExternalLink size={12} />
                        </a>
                      </td>

                      <td style={{ padding: 'var(--space-3) var(--space-2)', maxWidth: '200px' }}>
                        <div style={{ whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis', color: 'var(--color-text-secondary)' }} title={item.originalUrl}>
                          {item.originalUrl}
                        </div>
                        {(item.folder || item.tags?.length > 0) && (
                          <div className="link-metadata">
                            {item.folder && <span>📁 {item.folder}</span>}
                            {item.customDomain && <span>🌐 {item.customDomain}</span>}
                            {item.tags?.map((tag) => <span key={tag}>#{tag}</span>)}
                          </div>
                        )}
                      </td>

                      <td style={{ padding: 'var(--space-3) var(--space-2)' }}>
                        {isExpired ? (
                          <Badge variant="expired">Expirado</Badge>
                        ) : item.isActive ? (
                          <Badge variant="active">Ativo</Badge>
                        ) : (
                          <Badge variant="inactive">Inativo</Badge>
                        )}
                      </td>

                      <td style={{ padding: 'var(--space-3) var(--space-2)', textAlign: 'center', fontWeight: 700, color: 'var(--color-text-primary)' }}>
                        {item.totalClicks > 9999 ? (
                          <span style={{ display: 'inline-flex', alignItems: 'center', justifyContent: 'center', gap: '4px' }}>
                            <span style={{ fontFamily: 'var(--font-mono)', color: 'var(--color-accent)' }}>+9999</span>
                            <button
                              type="button"
                              onClick={() => showFullClicksModal(item.totalClicks)}
                              tabIndex={tabBase + 1}
                              title="Visualizar quantidade exata de cliques"
                              style={{
                                background: 'transparent',
                                border: 'none',
                                cursor: 'pointer',
                                color: 'var(--color-teal)',
                                display: 'inline-flex',
                                alignItems: 'center',
                                padding: '2px'
                              }}
                            >
                              <Eye size={15} />
                            </button>
                          </span>
                        ) : (
                          item.totalClicks.toLocaleString('pt-BR')
                        )}
                      </td>

                      <td style={{ padding: 'var(--space-3) var(--space-2)', color: 'var(--color-text-muted)', fontSize: '0.8rem' }}>
                        {new Date(item.createdAt).toLocaleDateString('pt-BR')}
                      </td>

                      <td style={{ padding: 'var(--space-3) var(--space-2)', textAlign: 'right' }}>
                        <div style={{ display: 'inline-flex', gap: '4px', justifyContent: 'flex-end' }}>
                          <Button
                            variant="ghost"
                            size="sm"
                            onClick={() => copyToClipboard(shortUrl, item.id)}
                            tabIndex={tabBase + 2}
                            title="Copiar URL Curta"
                            icon={copiedId === item.id ? <Check size={14} style={{ color: 'var(--color-success)' }} /> : <Copy size={14} />}
                            style={{ padding: '4px 8px' }}
                          />
                          <Button
                            variant="ghost"
                            size="sm"
                            onClick={() => setQrLink(item)}
                            tabIndex={tabBase + 3}
                            icon={<QrCode size={14} />}
                            title="Exibir ou baixar QR Code"
                            style={{ padding: '4px 8px' }}
                          />
                          <Button
                            variant="secondary"
                            size="sm"
                            onClick={() => onSelectStats(item.slug)}
                            tabIndex={tabBase + 4}
                            icon={<BarChart2 size={14} />}
                            title="Ver Analíticas de Cliques"
                            style={{ padding: '4px 8px' }}
                          />
                          {isExpired ? (
                            <Button
                              variant="secondary"
                              size="sm"
                              onClick={() => handleUpdateExpiration(item.slug, true, item.expiresAt)}
                              tabIndex={tabBase + 5}
                              icon={<RotateCcw size={14} style={{ color: 'var(--color-success)' }} />}
                              title="Reativar link expirado e definir nova validade"
                              style={{ padding: '4px 8px' }}
                            />
                          ) : (
                            <>
                              <Button
                                variant={item.isActive ? 'ghost' : 'secondary'}
                                size="sm"
                                onClick={() => handleToggleActive(item.slug, item.isActive)}
                                tabIndex={tabBase + 5}
                                icon={<Power size={14} style={{ color: item.isActive ? 'var(--color-text-muted)' : 'var(--color-success)' }} />}
                                title={item.isActive ? 'Desativar link' : 'Ativar link'}
                                style={{ padding: '4px 8px' }}
                              />
                              <Button
                                variant="ghost"
                                size="sm"
                                onClick={() => handleUpdateExpiration(item.slug, false, item.expiresAt)}
                                tabIndex={tabBase + 6}
                                icon={<Clock size={14} />}
                                title="Editar validade / expiração deste link"
                                style={{ padding: '4px 8px' }}
                              />
                            </>
                          )}
                          <Button
                            variant="ghost"
                            size="sm"
                            onClick={() => handleEditMetadata(item)}
                            tabIndex={tabBase + 7}
                            icon={<FolderPen size={14} />}
                            title="Editar pasta e etiquetas"
                            style={{ padding: '4px 8px' }}
                          />
                          <Button
                            variant="danger"
                            size="sm"
                            onClick={() => handleDeleteOne(item.slug)}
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

            {pagedData && pagedData.totalPages > 1 && (
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginTop: 'var(--space-4)', paddingTop: 'var(--space-4)', borderTop: '1px solid var(--color-border)' }}>
                <span style={{ fontSize: '0.85rem', color: 'var(--color-text-secondary)' }}>
                  Página {pagedData.page} de {pagedData.totalPages} ({pagedData.totalCount} links)
                </span>
                <div style={{ display: 'flex', gap: 'var(--space-2)' }}>
                  <Button
                    variant="secondary"
                    size="sm"
                    disabled={page <= 1}
                    onClick={() => setPage((p) => p - 1)}
                    tabIndex={100}
                  >
                    Anterior
                  </Button>
                  <Button
                    variant="secondary"
                    size="sm"
                    disabled={page >= pagedData.totalPages}
                    onClick={() => setPage((p) => p + 1)}
                    tabIndex={101}
                  >
                    Próxima
                  </Button>
                </div>
              </div>
            )}
          </div>
        )}
      </Card>
      {qrLink && <QrCodeDialog link={qrLink} onClose={() => setQrLink(null)} />}
    </div>
  );
};
