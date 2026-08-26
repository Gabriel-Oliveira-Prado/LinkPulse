import React, { useEffect, useState } from 'react';
import { LockKeyhole, UserRound, X } from 'lucide-react';
import { api } from '../lib/api.js';
import { Button } from './Button.jsx';
import { Input } from './Input.jsx';

export const AccountDialog = ({ open, onClose, onAuthenticated }) => {
  const [mode, setMode] = useState('login');
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (!open) return undefined;

    const handleEscape = (event) => {
      if (event.key === 'Escape') onClose();
    };
    document.addEventListener('keydown', handleEscape);
    return () => document.removeEventListener('keydown', handleEscape);
  }, [open, onClose]);

  if (!open) return null;

  const switchMode = (nextMode) => {
    setMode(nextMode);
    setPassword('');
    setConfirmation('');
    setError('');
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    setError('');

    if (mode === 'register' && password !== confirmation) {
      setError('As senhas não coincidem.');
      return;
    }

    setLoading(true);
    try {
      if (mode === 'register') {
        await api.register(username.trim(), password);
      } else {
        await api.login(username.trim(), password);
      }
      await onAuthenticated();
      onClose();
    } catch (requestError) {
      setError(requestError.message || 'Não foi possível concluir a operação.');
    } finally {
      setLoading(false);
    }
  };

  const isRegister = mode === 'register';

  return (
    <div className="account-dialog-backdrop" role="presentation" onMouseDown={(event) => {
      if (event.target === event.currentTarget) onClose();
    }}>
      <section
        className="account-dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby="account-dialog-title"
      >
        <div className="account-dialog__header">
          <div>
            <span className="account-dialog__eyebrow">Conta opcional</span>
            <h2 id="account-dialog-title">{isRegister ? 'Criar sua conta' : 'Entrar no LinkPulse'}</h2>
          </div>
          <button type="button" className="account-dialog__close" onClick={onClose} aria-label="Fechar">
            <X size={19} />
          </button>
        </div>

        <div className="account-dialog__tabs" role="tablist" aria-label="Acesso à conta">
          <button type="button" role="tab" aria-selected={!isRegister} className={!isRegister ? 'is-active' : ''} onClick={() => switchMode('login')}>
            Entrar
          </button>
          <button type="button" role="tab" aria-selected={isRegister} className={isRegister ? 'is-active' : ''} onClick={() => switchMode('register')}>
            Criar conta
          </button>
        </div>

        <p className="account-dialog__description">
          {isRegister
            ? 'Seus links de visitante serão mantidos e poderão ser acessados em outros navegadores.'
            : 'Entre para recuperar os links salvos na sua conta. Seus links de visitante também serão preservados.'}
        </p>

        <form className="account-dialog__form" onSubmit={handleSubmit}>
          <Input
            label="Nome de usuário"
            icon={<UserRound size={17} />}
            value={username}
            onChange={(event) => setUsername(event.target.value)}
            autoComplete="username"
            minLength={3}
            maxLength={50}
            required
            autoFocus
          />
          <Input
            label="Senha"
            icon={<LockKeyhole size={17} />}
            type="password"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            autoComplete={isRegister ? 'new-password' : 'current-password'}
            minLength={isRegister ? 12 : undefined}
            maxLength={128}
            required
          />
          {isRegister && (
            <Input
              label="Confirmar senha"
              icon={<LockKeyhole size={17} />}
              type="password"
              value={confirmation}
              onChange={(event) => setConfirmation(event.target.value)}
              autoComplete="new-password"
              minLength={12}
              maxLength={128}
              required
            />
          )}

          {isRegister && <span className="account-dialog__hint">Use pelo menos 12 caracteres.</span>}
          {error && <div className="account-dialog__error" role="alert">{error}</div>}

          <Button type="submit" size="lg" isLoading={loading} style={{ width: '100%' }}>
            {isRegister ? 'Criar conta e continuar' : 'Entrar'}
          </Button>
        </form>

        <p className="account-dialog__guest-note">
          Não quer uma conta? Feche esta janela e continue usando normalmente como visitante.
        </p>
      </section>
    </div>
  );
};
