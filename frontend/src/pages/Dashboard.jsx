import React, { useCallback, useEffect, useState } from 'react';
import Swal from 'sweetalert2';
import { api } from '../lib/api.js';
import { Card } from '../components/Card.jsx';
import { EmptyState } from '../components/EmptyState.jsx';
import { PulseLoader } from '../components/PulseLoader.jsx';
import { QrCodeDialog } from '../components/QrCodeDialog.jsx';
import { DashboardFilters } from '../components/dashboard/DashboardFilters.jsx';
import { DashboardSummary } from '../components/dashboard/DashboardSummary.jsx';
import { LinksTable } from '../components/dashboard/LinksTable.jsx';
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

  const buscarLinks = useCallback(async (targetPage) => {
    try {
      setLoading(true);
      setError(null);
      const res = await api.obterLinks(targetPage, 10, {
        busca: searchQuery.trim(),
        status: statusFilter,
        pasta: folderFilter.trim(),
        etiqueta: tagFilter.trim(),
        criadoEm: dateFilter
      });
      setPagedData(res);
    } catch (err) {
      setError(err.message || 'Erro ao carregar lista de links.');
    } finally {
      setLoading(false);
    }
  }, [dateFilter, folderFilter, searchQuery, statusFilter, tagFilter]);

  useEffect(() => {
    const timeoutId = setTimeout(() => buscarLinks(page), 250);
    return () => clearTimeout(timeoutId);
  }, [buscarLinks, page]);

  useEffect(() => {
    setPage(1);
  }, [dateFilter, folderFilter, searchQuery, statusFilter, tagFilter]);

  const alternarAtivacao = async (codigo, ativoAtual) => {
    const nomeAcao = ativoAtual ? 'desativar' : 'ativar';
    const res = await showConfirm({
      title: `${ativoAtual ? 'Desativar' : 'Ativar'} Link`,
      text: `Deseja realmente ${nomeAcao} o link /r/${codigo}?`,
      confirmButtonText: `Sim, ${nomeAcao}`,
      cancelButtonText: 'Cancelar',
      isDanger: ativoAtual
    });

    if (!res.isConfirmed) return;

    setPagedData((prev) => {
      if (!prev) return prev;
      return {
        ...prev,
        itens: prev.itens.map((item) => (
          item.codigo === codigo ? { ...item, ativo: !item.ativo } : item
        ))
      };
    });

    try {
      await api.alternarLink(codigo);
      showToast({ title: `Link ${ativoAtual ? 'desativado' : 'ativado'} com sucesso!`, icon: 'success' });
      buscarLinks(page);
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || 'Falha ao alterar status.', icon: 'error' });
      buscarLinks(page);
    }
  };

  const atualizarExpiracao = async (codigo, expirado, expiracaoAtual) => {
    let defaultDatetime = '';
    if (expiracaoAtual) {
      const dt = new Date(expiracaoAtual);
      dt.setMinutes(dt.getMinutes() - dt.getTimezoneOffset());
      defaultDatetime = dt.toISOString().slice(0, 16);
    }

    const { value: selectedDatetime, isConfirmed } = await Swal.fire({
      title: expirado ? 'Reativar Link Expirado' : 'Editar Validade do Link',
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
        itens: prev.itens.map((item) => (
          item.codigo === codigo ? { ...item, expiraEm: newExpiresAt, ativo: true } : item
        ))
      };
    });

    try {
      await api.atualizarExpiracaoLink(codigo, newExpiresAt);
      showToast({ title: expirado ? 'Link reativado com sucesso!' : 'Validade do link atualizada!', icon: 'success' });
      buscarLinks(page);
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || 'Falha ao atualizar validade.', icon: 'error' });
      buscarLinks(page);
    }
  };

  const excluirLink = async (codigo) => {
    const res = await showConfirm({
      title: 'Excluir Link do Histórico',
      text: `Deseja realmente apagar o link /r/${codigo} permanentemente?`,
      confirmButtonText: 'Sim, excluir',
      cancelButtonText: 'Cancelar',
      isDanger: true
    });

    if (!res.isConfirmed) return;

    setPagedData((prev) => {
      if (!prev) return prev;
      const novosItens = prev.itens.filter((item) => item.codigo !== codigo);
      return {
        ...prev,
        itens: novosItens,
        totalItens: Math.max(0, prev.totalItens - 1)
      };
    });

    try {
      await api.excluirLink(codigo);
      showToast({ title: 'Link excluído com sucesso!', icon: 'success' });
      buscarLinks(page);
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || 'Falha ao excluir link.', icon: 'error' });
      buscarLinks(page);
    }
  };

  const excluirTodosLinks = async () => {
    const res = await showConfirm({
      title: 'Limpar todo o histórico',
      text: 'Tem certeza que deseja apagar TODOS os links encurtados? Esta ação é irreversível.',
      confirmButtonText: 'Sim, apagar tudo',
      cancelButtonText: 'Cancelar',
      isDanger: true
    });

    if (!res.isConfirmed) return;

    setPagedData({
      itens: [],
      totalItens: 0,
      pagina: 1,
      tamanhoPagina: 10,
      totalPaginas: 1
    });

    try {
      await api.excluirTodosLinks();
      showToast({ title: 'Histórico totalmente limpo!', icon: 'success' });
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || 'Falha ao limpar histórico.', icon: 'error' });
      buscarLinks(1);
    }
  };

  const copiarParaAreaTransferencia = async (url, id) => {
    try {
      await navigator.clipboard.writeText(url);
      setCopiedId(id);
      showToast({ title: 'Copiado para a área de transferência', icon: 'success' });
      setTimeout(() => setCopiedId(null), 2000);
    } catch {
      showToast({ title: 'Não foi possível copiar automaticamente', icon: 'error' });
    }
  };

  const exibirTotalCliques = (clicks) => {
    showAlert({
      title: 'Total de Cliques',
      text: `${clicks.toLocaleString('pt-BR')} cliques no total`,
      icon: 'info'
    });
  };

  const editarMetadados = async (item) => {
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
        document.getElementById('swal-folder').value = item.pasta || '';
        document.getElementById('swal-tags').value = (item.etiquetas || []).join(', ');
        document.getElementById('swal-custom-domain').value = item.dominioPersonalizado || '';
      },
      showCancelButton: true,
      confirmButtonText: 'Salvar',
      cancelButtonText: 'Cancelar',
      focusConfirm: false,
      preConfirm: () => ({
        pasta: document.getElementById('swal-folder').value.trim(),
        etiquetas: document.getElementById('swal-tags').value.split(',').map((tag) => tag.trim()).filter(Boolean),
        dominioPersonalizado: document.getElementById('swal-custom-domain').value.trim()
      })
    });
    if (!result.isConfirmed) return;

    try {
      await api.atualizarMetadadosLink(
        item.codigo,
        result.value.pasta,
        result.value.etiquetas,
        result.value.dominioPersonalizado
      );
      showToast({ title: 'Organização atualizada!', icon: 'success' });
      buscarLinks(page);
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || 'Falha ao organizar o link.', icon: 'error' });
    }
  };

  const exportarCsv = async () => {
    try {
      const blob = await api.baixarLinksCsv();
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

  const items = pagedData?.itens || [];

  const limparFiltros = () => {
    setSearchQuery('');
    setStatusFilter('all');
    setDateFilter('');
    setFolderFilter('');
    setTagFilter('');
  };

  return (
    <div className="dashboard-page">
      <DashboardSummary
        items={items}
        totalItems={pagedData?.totalItens || 0}
        onExport={exportarCsv}
        onClear={excluirTodosLinks}
      />

      <Card>
        <div className="dashboard-card-header">
          <h3>Meus Links Encurtados</h3>
          <DashboardFilters
            searchQuery={searchQuery}
            statusFilter={statusFilter}
            dateFilter={dateFilter}
            folderFilter={folderFilter}
            tagFilter={tagFilter}
            onSearchChange={setSearchQuery}
            onStatusChange={setStatusFilter}
            onDateChange={setDateFilter}
            onFolderChange={setFolderFilter}
            onTagChange={setTagFilter}
            onClear={limparFiltros}
          />
        </div>

        {error && <div className="dashboard-error">{error}</div>}

        {loading && !pagedData ? (
          <PulseLoader label="Carregando seus links..." />
        ) : items.length === 0 ? (
          <EmptyState
            title="Nenhum link encontrado"
            description="Nenhum link corresponde aos filtros selecionados. Clique em 'Limpar filtros' ou 'Novo link' no menu para encurtar!"
          />
        ) : (
          <LinksTable
            items={items}
            copiedId={copiedId}
            page={page}
            pagination={pagedData}
            onCopy={copiarParaAreaTransferencia}
            onOpenQrCode={setQrLink}
            onSelectStats={onSelectStats}
            onShowTotalClicks={exibirTotalCliques}
            onUpdateExpiration={atualizarExpiracao}
            onToggle={alternarAtivacao}
            onEditMetadata={editarMetadados}
            onDelete={excluirLink}
            onPageChange={setPage}
          />
        )}
      </Card>

      {qrLink && <QrCodeDialog link={qrLink} onClose={() => setQrLink(null)} />}
    </div>
  );
};
