import React, { useState } from 'react';
import { Check, Copy, Eye, EyeOff, KeyRound, LockKeyhole, Mail, MailCheck, X } from 'lucide-react';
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

export const AccountDialog = ({ onClose, onAuthenticated, resetToken = '', motivo = null }) => {
  const [mode, setMode] = useState(resetToken ? 'reset' : 'login');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [recoveryCodeInput, setRecoveryCodeInput] = useState('');
  const [issuedRecoveryCode, setIssuedRecoveryCode] = useState('');
  const [emailSent, setEmailSent] = useState(false);
  const [copied, setCopied] = useState(false);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const alterarModo = (nextMode) => {
    setMode(nextMode);
    setPassword('');
    setConfirmation('');
    setRecoveryCodeInput('');
    setEmailSent(false);
    setError('');
  };

  const enviarFormulario = async (event) => {
    event.preventDefault();
    setError('');

    if (['register', 'recover', 'reset'].includes(mode) && password !== confirmation) {
      setError('As senhas não coincidem.');
      return;
    }

    setLoading(true);
    try {
      if (mode === 'register') {
        const result = await api.cadastrar(email.trim(), password);
        setIssuedRecoveryCode(result.codigoRecuperacao);
      } else if (mode === 'forgot') {
        await api.solicitarRedefinicaoSenha(email.trim());
        setEmailSent(true);
        return;
      } else if (mode === 'reset') {
        const result = await api.redefinirSenha(resetToken, password);
        setIssuedRecoveryCode(result.codigoRecuperacao);
      } else if (mode === 'recover') {
        const result = await api.recuperarConta(email.trim(), recoveryCodeInput.trim(), password);
        setIssuedRecoveryCode(result.codigoRecuperacao);
      } else {
        await api.entrar(email.trim(), password);
      }

      await onAuthenticated();
      if (mode === 'login') onClose();
    } catch (requestError) {
      setError(requestError.message || 'Não foi possível concluir a operação.');
    } finally {
      setLoading(false);
    }
  };

  if (emailSent) {
    return (
      <ModalShell onClose={onClose} labelledBy="email-sent-title">
        <div className="account-dialog__header">
          <div>
            <span className="account-dialog__eyebrow">Verifique sua caixa de entrada</span>
            <h2 id="email-sent-title">Solicitação recebida</h2>
          </div>
        </div>
        <MailCheck size={34} className="account-settings-icon" />
        <p className="account-dialog__description">
          Se houver uma conta com esse e-mail, enviaremos um link temporário para redefinir a senha.
        </p>
        <div className="account-dialog__form">
          <Button type="button" onClick={() => alterarModo('login')}>Voltar para entrar</Button>
          <Button type="button" variant="ghost" onClick={() => alterarModo('recover')}>Usar código de recuperação</Button>
        </div>
      </ModalShell>
    );
  }

  const copiarCodigoRecuperacao = async () => {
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
          Este código aparece somente agora. Ele permite recuperar sua conta mesmo sem acesso ao e-mail.
        </p>
        <code className="account-recovery-code">{issuedRecoveryCode}</code>
        {error && <div className="account-dialog__error" role="alert">{error}</div>}
        <div className="account-dialog__form" style={{ marginTop: 'var(--space-4)' }}>
          <Button type="button" variant="secondary" icon={copied ? <Check size={16} /> : <Copy size={16} />} onClick={copiarCodigoRecuperacao}>
            {copied ? 'Código copiado' : 'Copiar código'}
          </Button>
          <Button type="button" onClick={onClose}>Já salvei o código</Button>
        </div>
      </ModalShell>
    );
  }

  const isRegister = mode === 'register';
  const isRecovery = mode === 'recover';
  const isForgot = mode === 'forgot';
  const isReset = mode === 'reset';
  const requiresNewPassword = isRegister || isRecovery || isReset;
  const title = isRegister
    ? 'Criar sua conta'
    : isRecovery
      ? 'Recuperar com código'
      : isForgot
        ? 'Esqueci minha senha'
        : isReset
          ? 'Crie uma nova senha'
          : 'Entrar no LinkPulse';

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

      {!isRecovery && !isForgot && !isReset && (
        <div className="account-dialog__tabs" role="tablist" aria-label="Acesso à conta">
          <button type="button" role="tab" aria-selected={!isRegister} className={!isRegister ? 'is-active' : ''} onClick={() => alterarModo('login')}>
            Entrar
          </button>
          <button type="button" role="tab" aria-selected={isRegister} className={isRegister ? 'is-active' : ''} onClick={() => alterarModo('register')}>
            Criar conta
          </button>
        </div>
      )}

      <p className="account-dialog__description">
        {motivo && !isRecovery && !isForgot && !isReset
          ? motivo
          : isRegister
          ? 'Seus links de visitante serão mantidos e poderão ser acessados em outros navegadores.'
          : isRecovery
            ? 'Use o código salvo ao criar a conta. Após a recuperação, você receberá um novo código.'
            : isForgot
              ? 'Informe seu e-mail para receber um link temporário de redefinição.'
              : isReset
                ? 'O link é de uso único. Escolha uma senha com pelo menos 12 caracteres.'
                : 'Entre para recuperar seus links. Links feitos nesta sessão visitante também serão preservados.'}
      </p>

      <form className="account-dialog__form" onSubmit={enviarFormulario}>
        {!isReset && (
          <Input
            label="E-mail"
            icon={<Mail size={17} />}
            type="email"
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            autoComplete="email"
            maxLength={254}
            required
            autoFocus
          />
        )}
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
        {!isForgot && (
          <PasswordInput
            label={isRecovery || isReset ? 'Nova senha' : 'Senha'}
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            autoComplete={requiresNewPassword ? 'new-password' : 'current-password'}
            minLength={requiresNewPassword ? 12 : undefined}
            maxLength={128}
            required
            autoFocus={isReset}
          />
        )}
        {requiresNewPassword && (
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

        {requiresNewPassword && (
          <span className={`account-dialog__hint ${password.length >= 12 ? 'is-valid' : ''}`}>
            {password.length >= 12 ? 'Senha com tamanho suficiente.' : 'Use pelo menos 12 caracteres.'}
          </span>
        )}
        {error && <div className="account-dialog__error" role="alert">{error}</div>}

        <Button type="submit" size="lg" isLoading={loading} style={{ width: '100%' }}>
          {isRegister
            ? 'Criar conta e continuar'
            : isForgot
              ? 'Enviar link de redefinição'
              : isRecovery || isReset
                ? 'Redefinir senha'
                : 'Entrar'}
        </Button>
      </form>

      <div className="account-dialog__footer-actions">
        {mode === 'login' && (
          <button type="button" onClick={() => alterarModo('forgot')}>Esqueci minha senha</button>
        )}
        {isForgot && (
          <button type="button" onClick={() => alterarModo('recover')}>Usar código de recuperação</button>
        )}
        {isRecovery && (
          <button type="button" onClick={() => alterarModo('forgot')}>Receber link por e-mail</button>
        )}
        {(isForgot || isRecovery) && (
          <button type="button" onClick={() => alterarModo('login')}>Voltar para entrar</button>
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
