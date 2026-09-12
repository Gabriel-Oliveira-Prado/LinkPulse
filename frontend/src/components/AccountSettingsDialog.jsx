import React, { useState } from 'react';
import { KeyRound, LogOut, ShieldCheck, Trash2, X } from 'lucide-react';
import { api } from '../lib/api.js';
import { Button } from './Button.jsx';
import { PasswordInput } from './PasswordInput.jsx';
import { ModalShell } from './ModalShell.jsx';

export const AccountSettingsDialog = ({ email, onClose, onSessionChanged }) => {
  const [view, setView] = useState('main');
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [deleteConfirmed, setDeleteConfirmed] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const executarOperacao = async (operacao) => {
    setLoading(true);
    setError('');
    try {
      await operacao();
      await onSessionChanged();
      onClose();
    } catch (requestError) {
      setError(requestError.message || 'Não foi possível concluir a operação.');
    } finally {
      setLoading(false);
    }
  };

  const alterarSenha = async (event) => {
    event.preventDefault();
    if (newPassword !== confirmation) {
      setError('As novas senhas não coincidem.');
      return;
    }
    await executarOperacao(() => api.alterarSenha(currentPassword, newPassword));
  };

  const excluirConta = async (event) => {
    event.preventDefault();
    if (!deleteConfirmed) {
      setError('Confirme que deseja excluir permanentemente a conta.');
      return;
    }
    await executarOperacao(() => api.excluirConta(currentPassword));
  };

  return (
    <ModalShell onClose={onClose} labelledBy="account-settings-title">
      <div className="account-dialog__header">
        <div>
          <span className="account-dialog__eyebrow">{email}</span>
          <div className="account-dialog__title-row">
            <ShieldCheck size={22} className="account-dialog__title-icon" />
            <h2 id="account-settings-title">Segurança da conta</h2>
          </div>
        </div>
        <button type="button" className="account-dialog__close" onClick={onClose} aria-label="Fechar">
          <X size={19} />
        </button>
      </div>

      {view === 'main' && (
        <div className="account-settings-list">
          <button type="button" onClick={() => setView('password')}>
            <KeyRound size={19} />
            <span><strong>Alterar senha</strong><small>Revoga os outros cookies da conta.</small></span>
          </button>
          <button type="button" onClick={() => setView('revoke')}>
            <LogOut size={19} />
            <span><strong>Encerrar todas as sessões</strong><small>Também sai deste navegador.</small></span>
          </button>
          <button type="button" className="is-danger" onClick={() => setView('delete')}>
            <Trash2 size={19} />
            <span><strong>Excluir conta</strong><small>Apaga links e analytics permanentemente.</small></span>
          </button>
        </div>
      )}

      {view === 'password' && (
        <form className="account-dialog__form account-settings-form" onSubmit={alterarSenha}>
          <p className="account-dialog__description">Use uma nova senha com pelo menos 12 caracteres.</p>
          <PasswordInput label="Senha atual" autoComplete="current-password" value={currentPassword} onChange={(event) => setCurrentPassword(event.target.value)} required autoFocus />
          <PasswordInput label="Nova senha" autoComplete="new-password" minLength={12} maxLength={128} value={newPassword} onChange={(event) => setNewPassword(event.target.value)} required />
          <PasswordInput label="Confirmar nova senha" autoComplete="new-password" minLength={12} maxLength={128} value={confirmation} onChange={(event) => setConfirmation(event.target.value)} required />
          <span className={`account-dialog__hint ${newPassword.length >= 12 ? 'is-valid' : ''}`}>
            {newPassword.length >= 12 ? 'Senha com tamanho suficiente.' : 'Use pelo menos 12 caracteres.'}
          </span>
          {error && <div className="account-dialog__error" role="alert">{error}</div>}
          <Button type="submit" isLoading={loading}>Alterar senha</Button>
          <Button type="button" variant="ghost" onClick={() => setView('main')}>Voltar</Button>
        </form>
      )}

      {view === 'revoke' && (
        <div className="account-dialog__form account-settings-form">
          <p className="account-dialog__description">
            Todos os cookies desta conta serão invalidados. Você continuará como visitante neste navegador.
          </p>
          {error && <div className="account-dialog__error" role="alert">{error}</div>}
          <Button type="button" isLoading={loading} onClick={() => executarOperacao(() => api.revogarSessoes())}>Encerrar todas as sessões</Button>
          <Button type="button" variant="ghost" onClick={() => setView('main')}>Cancelar</Button>
        </div>
      )}

      {view === 'delete' && (
        <form className="account-dialog__form account-settings-form" onSubmit={excluirConta}>
          <p className="account-dialog__description">
            Esta operação não pode ser desfeita. Todos os links e analytics da conta serão apagados.
          </p>
          <PasswordInput label="Confirme sua senha" autoComplete="current-password" value={currentPassword} onChange={(event) => setCurrentPassword(event.target.value)} required autoFocus />
          <label className="account-delete-confirmation">
            <input type="checkbox" checked={deleteConfirmed} onChange={(event) => setDeleteConfirmed(event.target.checked)} />
            Entendo que a exclusão é permanente.
          </label>
          {error && <div className="account-dialog__error" role="alert">{error}</div>}
          <Button type="submit" variant="danger" isLoading={loading}>Excluir conta permanentemente</Button>
          <Button type="button" variant="ghost" onClick={() => setView('main')}>Cancelar</Button>
        </form>
      )}
    </ModalShell>
  );
};
