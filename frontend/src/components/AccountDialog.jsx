import React, { useState } from 'react';
import { Check, Copy, Eye, EyeOff, KeyRound, LockKeyhole, UserRound, X } from 'lucide-react';
import { api } from '../lib/api.js';
import { Button } from './Button.jsx';
import { Input } from './Input.jsx';
import { ModalShell } from './ModalShell.jsx';

export const PasswordInput = ({ label, ...props }) => {
  const [visible, setVisible] = useState(false);
  return (
    <Input
      {...props}
      label={label}
      icon={<LockKeyhole size={17} />}
      type={visible ? 'text' : 'password'}
      suffix={(
        <button
          type="button"
          className="account-password-toggle"
          onClick={() => setVisible((current) => !current)}
          aria-label={visible ? 'Ocultar senha' : 'Mostrar senha'}
        >
          {visible ? <EyeOff size={16} /> : <Eye size={16} />}
        </button>
      )}
    />
  );
};

export const AccountDialog = ({ onClose, onAuthenticated }) => {
  const [mode, setMode] = useState('login');
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [recoveryCodeInput, setRecoveryCodeInput] = useState('');
  const [issuedRecoveryCode, setIssuedRecoveryCode] = useState('');
  const [copied, setCopied] = useState(false);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const switchMode = (nextMode) => {
    setMode(nextMode);
    setPassword('');
    setConfirmation('');
    setRecoveryCodeInput('');
    setError('');
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    setError('');

    if (mode !== 'login' && password !== confirmation) {
      setError('As senhas não coincidem.');
      return;
    }

    setLoading(true);
    try {
      if (mode === 'register') {
        const result = await api.register(username.trim(), password);
        setIssuedRecoveryCode(result.recoveryCode);
      } else if (mode === 'recover') {
        const result = await api.recover(username.trim(), recoveryCodeInput.trim(), password);
        setIssuedRecoveryCode(result.recoveryCode);
      } else {
        await api.login(username.trim(), password);
      }

      await onAuthenticated();
      if (mode === 'login') onClose();
    } catch (requestError) {
      setError(requestError.message || 'Não foi possível concluir a operação.');
    } finally {
      setLoading(false);
    }
  };

  const copyRecoveryCode = async () => {
    try {
      await navigator.clipboard.writeText(issuedRecoveryCode);
      setCopied(true);
    } catch {
      setError('Não foi possível copiar automaticamente. Selecione e copie o código exibido.');
    }
  };

  if (issuedRecoveryCode) {
    return (
      <ModalShell onClose={onClose} labelledBy="recovery-code-title">
        <div className="account-dialog__header">
          <div>
            <span className="account-dialog__eyebrow">Guarde em local seguro</span>
            <h2 id="recovery-code-title">Seu código de recuperação</h2>
          </div>
        </div>
        <p className="account-dialog__description">
          Este código aparece somente agora. Ele permite redefinir sua senha sem e-mail.
        </p>
        <code className="account-recovery-code">{issuedRecoveryCode}</code>
        {error && <div className="account-dialog__error" role="alert">{error}</div>}
        <div className="account-dialog__form" style={{ marginTop: 'var(--space-4)' }}>
          <Button type="button" variant="secondary" icon={copied ? <Check size={16} /> : <Copy size={16} />} onClick={copyRecoveryCode}>
            {copied ? 'Código copiado' : 'Copiar código'}
          </Button>
          <Button type="button" onClick={onClose}>Já salvei o código</Button>
        </div>
      </ModalShell>
    );
  }

  const isRegister = mode === 'register';
  const isRecovery = mode === 'recover';
  const title = isRegister ? 'Criar sua conta' : isRecovery ? 'Recuperar sua conta' : 'Entrar no LinkPulse';

  return (
    <ModalShell onClose={onClose} labelledBy="account-dialog-title">
      <div className="account-dialog__header">
        <div>
          <span className="account-dialog__eyebrow">Conta opcional</span>
          <h2 id="account-dialog-title">{title}</h2>
        </div>
        <button type="button" className="account-dialog__close" onClick={onClose} aria-label="Fechar">
          <X size={19} />
        </button>
      </div>

      {!isRecovery && (
        <div className="account-dialog__tabs" role="tablist" aria-label="Acesso à conta">
          <button type="button" role="tab" aria-selected={!isRegister} className={!isRegister ? 'is-active' : ''} onClick={() => switchMode('login')}>
            Entrar
          </button>
          <button type="button" role="tab" aria-selected={isRegister} className={isRegister ? 'is-active' : ''} onClick={() => switchMode('register')}>
            Criar conta
          </button>
        </div>
      )}

      <p className="account-dialog__description">
        {isRegister
          ? 'Seus links de visitante serão mantidos e poderão ser acessados em outros navegadores.'
          : isRecovery
            ? 'Use o código salvo ao criar a conta. Após a recuperação, você receberá um novo código.'
            : 'Entre para recuperar seus links. Links feitos nesta sessão visitante também serão preservados.'}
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
        {isRecovery && (
          <Input
            label="Código de recuperação"
            icon={<KeyRound size={17} />}
            value={recoveryCodeInput}
            onChange={(event) => setRecoveryCodeInput(event.target.value)}
            autoComplete="off"
            maxLength={64}
            required
          />
        )}
        <PasswordInput
          label={isRecovery ? 'Nova senha' : 'Senha'}
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          autoComplete={isRegister || isRecovery ? 'new-password' : 'current-password'}
          minLength={isRegister || isRecovery ? 12 : undefined}
          maxLength={128}
          required
        />
        {(isRegister || isRecovery) && (
          <PasswordInput
            label="Confirmar senha"
            value={confirmation}
            onChange={(event) => setConfirmation(event.target.value)}
            autoComplete="new-password"
            minLength={12}
            maxLength={128}
            required
          />
        )}

        {(isRegister || isRecovery) && (
          <span className={`account-dialog__hint ${password.length >= 12 ? 'is-valid' : ''}`}>
            {password.length >= 12 ? 'Senha com tamanho suficiente.' : 'Use pelo menos 12 caracteres.'}
          </span>
        )}
        {error && <div className="account-dialog__error" role="alert">{error}</div>}

        <Button type="submit" size="lg" isLoading={loading} style={{ width: '100%' }}>
          {isRegister ? 'Criar conta e continuar' : isRecovery ? 'Redefinir senha' : 'Entrar'}
        </Button>
      </form>

      <div className="account-dialog__footer-actions">
        {!isRecovery ? (
          <button type="button" onClick={() => switchMode('recover')}>Esqueci minha senha</button>
        ) : (
          <button type="button" onClick={() => switchMode('login')}>Voltar para entrar</button>
        )}
      </div>

      <p className="account-dialog__guest-note">
        Não quer uma conta? Feche esta janela e continue normalmente como visitante.
      </p>
      {isRegister && (
        <p className="account-dialog__legal-note">
          Ao criar uma conta, você concorda com os{' '}
          <a href="/legal/termos" target="_blank" rel="noreferrer">Termos de Uso</a> e declara que leu a{' '}
          <a href="/legal/privacidade" target="_blank" rel="noreferrer">Política de Privacidade</a>.
        </p>
      )}
    </ModalShell>
  );
};
