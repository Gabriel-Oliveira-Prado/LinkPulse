import React, { useState } from 'react';
import Swal from 'sweetalert2';
import { api } from '../lib/api.js';
import { useLinks } from '../hooks/useLinks.js';
import { Card } from '../components/Card.jsx';
import { EmptyState } from '../components/EmptyState.jsx';
import { PulseLoader } from '../components/PulseLoader.jsx';
import { QrCodeDialog } from '../components/QrCodeDialog.jsx';
import { DashboardFilters } from '../components/dashboard/DashboardFilters.jsx';
import { DashboardSummary } from '../components/dashboard/DashboardSummary.jsx';
import { LinksTable } from '../components/dashboard/LinksTable.jsx';
import { showConfirm, showAlert, showToast } from '../lib/swal.js';
import { normalizarDominioPersonalizado, obterErroDominioPersonalizado } from '../lib/customDomains.js';

export const Dashboard = ({ onSelectStats }) => {
  const { pagedData, page, loading, error, filters, setPage, changeFilters, clearFilters, refresh } = useLinks();
  const [saving, setSaving] = useState(false);
  const [copiedId, setCopiedId] = useState(null);
  const [qrLink, setQrLink] = useState(null);

  const executarAlteracao = async (operacao, mensagemSucesso, mensagemErro) => {
    setSaving(true);
    try {
      await operacao();
      showToast({ title: mensagemSucesso, icon: 'success' });
      refresh();
    } catch (err) {
      showAlert({ title: 'Erro', text: err.message || mensagemErro, icon: 'error' });
    } finally {
      setSaving(false);
    }
  };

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

    await executarAlteracao(
      () => api.alternarLink(codigo),
      `Link ${ativoAtual ? 'desativado' : 'ativado'} com sucesso!`,
      'Falha ao alterar status.'
    );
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

    await executarAlteracao(
      () => api.atualizarExpiracaoLink(codigo, selectedDatetime),
      expirado ? 'Link reativado com sucesso!' : 'Validade do link atualizada!',
      'Falha ao atualizar validade.'
    );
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

    await executarAlteracao(() => api.excluirLink(codigo), 'Link excluído com sucesso!', 'Falha ao excluir link.');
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

    await executarAlteracao(() => api.excluirTodosLinks(), 'Histórico totalmente limpo!', 'Falha ao limpar histórico.');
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
          <label for="swal-custom-domain">Domínio do link curto</label>
          <input id="swal-custom-domain" class="swal2-input" maxlength="253" placeholder="go.seudominio.com" />
          <small>Use um domínio seu, sem https://. O DNS e o HTTPS devem apontar para esta instalação do LinkPulse.</small>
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
      preConfirm: () => {
        const customDomainValue = document.getElementById('swal-custom-domain').value;
        const domainError = obterErroDominioPersonalizado(customDomainValue);
        if (domainError) {
          Swal.showValidationMessage(domainError);
          return false;
        }

        return {
          pasta: document.getElementById('swal-folder').value.trim(),
          etiquetas: document.getElementById('swal-tags').value.split(',').map((tag) => tag.trim()).filter(Boolean),
          dominioPersonalizado: normalizarDominioPersonalizado(customDomainValue)
        };
      }
    });
    if (!result.isConfirmed) return;

    await executarAlteracao(
      () => api.atualizarMetadadosLink(
        item.codigo,
        result.value.pasta,
        result.value.etiquetas,
        result.value.dominioPersonalizado
      ),
      'Organização atualizada!',
      'Falha ao organizar o link.'
    );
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

  return (
    <div className="dashboard-page">
      <DashboardSummary
        items={items}
        totalItems={pagedData?.totalItens || 0}
        onExport={exportarCsv}
        onClear={excluirTodosLinks}
        busy={saving || loading}
      />

      <Card>
        <div className="dashboard-card-header">
          <h3>Meus Links Encurtados</h3>
          <DashboardFilters
            filters={filters}
            onChange={changeFilters}
            onClear={clearFilters}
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
            busy={saving || loading}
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
