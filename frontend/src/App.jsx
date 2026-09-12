import React, { useEffect, useState, lazy, Suspense } from 'react';
import { Home } from './pages/Home.jsx';
import { Dashboard } from './pages/Dashboard.jsx';
import { LegalPage } from './pages/LegalPage.jsx';
import { Logo } from './components/Logo.jsx';
import { PulseLoader } from './components/PulseLoader.jsx';
import { Button } from './components/Button.jsx';
import { AccountDialog } from './components/AccountDialog.jsx';
import { AccountSettingsDialog } from './components/AccountSettingsDialog.jsx';
import { AppHeader } from './components/AppHeader.jsx';
import { SiteFooter } from './components/SiteFooter.jsx';
import { api } from './lib/api.js';
import { showConfirm } from './lib/swal.js';

const LinkStats = lazy(() => import('./pages/LinkStats.jsx').then(m => ({ default: m.LinkStats })));

const LEGAL_PATHS = {
  privacy: '/legal/privacidade',
  terms: '/legal/termos',
  cookies: '/legal/cookies'
};

const obterPaginaPeloCaminho = () => {
  const currentPath = window.location.pathname.replace(/\/+$/, '') || '/';
  const match = Object.entries(LEGAL_PATHS)
    .find(([, path]) => currentPath === path);

  return match ? `legal-${match[0]}` : 'home';
};

export const App = () => {
  const [activeTab, setActiveTab] = useState(obterPaginaPeloCaminho);
  const [selectedSlug, setSelectedSlug] = useState(null);
  const [sessionState, setSessionState] = useState('checking');
  const [session, setSession] = useState({
    visitante: true,
    email: null,
    retencaoAnalyticsDias: null
  });
  const [sessionVersion, setSessionVersion] = useState(0);
  const [passwordResetToken, setPasswordResetToken] = useState(() =>
    new URLSearchParams(window.location.hash.slice(1)).get('resetToken') || '');
  const [accountDialogOpen, setAccountDialogOpen] = useState(() => Boolean(
    new URLSearchParams(window.location.hash.slice(1)).get('resetToken')));
  const [accountSettingsOpen, setAccountSettingsOpen] = useState(false);

  useEffect(() => {
    let active = true;

    const inicializarSessao = async () => {
      try {
        await api.inicializarSeguranca();
        await api.garantirSessao();
        const currentSession = await api.obterSessao();
        if (active) {
          setSession(currentSession);
          setSessionState('ready');
        }
      } catch {
        if (active) setSessionState('error');
      }
    };

    const tratarNaoAutorizado = () => setSessionState('error');
    window.addEventListener('linkpulse:unauthorized', tratarNaoAutorizado);
    inicializarSessao();

    return () => {
      active = false;
      window.removeEventListener('linkpulse:unauthorized', tratarNaoAutorizado);
    };
  }, []);

  useEffect(() => {
    const tratarHistoricoNavegador = () => {
      setActiveTab(obterPaginaPeloCaminho());
      setSelectedSlug(null);
      window.scrollTo(0, 0);
    };

    window.addEventListener('popstate', tratarHistoricoNavegador);
    return () => window.removeEventListener('popstate', tratarHistoricoNavegador);
  }, []);

  useEffect(() => {
    const legalTitles = {
      'legal-privacy': 'Política de Privacidade — LinkPulse',
      'legal-terms': 'Termos de Uso — LinkPulse',
      'legal-cookies': 'Política de Cookies — LinkPulse'
    };

    document.title = legalTitles[activeTab] ?? 'LinkPulse — Encurtador de URL & Analytics';
  }, [activeTab]);

  const navegarPara = (tab) => {
    const legalType = tab.startsWith('legal-') ? tab.slice('legal-'.length) : null;
    const nextPath = legalType ? LEGAL_PATHS[legalType] : '/';

    if (window.location.pathname !== nextPath) {
      window.history.pushState({}, '', nextPath);
    }

    setActiveTab(tab);
    if (tab !== 'stats') setSelectedSlug(null);
    window.scrollTo(0, 0);
  };

  const selecionarEstatisticas = (slug) => {
    if (window.location.pathname !== '/') {
      window.history.replaceState({}, '', '/');
    }
    setSelectedSlug(slug);
    setActiveTab('stats');
  };

  const atualizarContaAutenticada = async () => {
    const currentSession = await api.obterSessao();
    setSession(currentSession);
    setSessionVersion((version) => version + 1);
    if (passwordResetToken) {
      setPasswordResetToken('');
      window.history.replaceState({}, '', '/');
    }
    navegarPara('home');
  };

  const fecharDialogoConta = () => {
    setAccountDialogOpen(false);
    if (passwordResetToken) {
      setPasswordResetToken('');
      window.history.replaceState({}, '', '/');
    }
  };

  const sairDaConta = async () => {
    const { isConfirmed } = await showConfirm({
      title: 'Deseja sair da conta?',
      text: 'Você continuará usando o LinkPulse como visitante neste navegador.',
      confirmButtonText: 'Sim, sair',
      isDanger: false
    });
    if (!isConfirmed) return;

    try {
      await api.sair();
      await atualizarContaAutenticada();
    } catch {
      setSessionState('error');
    }
  };

  const isLegalPage = activeTab.startsWith('legal-');

  if (sessionState === 'checking' && !isLegalPage) {
    return (
      <main style={{ minHeight: '100vh', display: 'grid', placeItems: 'center' }}>
        <PulseLoader label="Preparando seu espaço..." />
      </main>
    );
  }

  if (sessionState === 'error' && !isLegalPage) {
    return (
      <main style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', padding: 'var(--space-6)' }}>
        <div style={{ maxWidth: 420, textAlign: 'center', display: 'grid', gap: 'var(--space-4)' }}>
          <Logo />
          <p style={{ color: 'var(--color-text-secondary)', margin: 0 }}>
            Não foi possível iniciar sua sessão anônima. Verifique se o servidor está disponível.
          </p>
          <Button onClick={() => window.location.reload()}>Tentar novamente</Button>
        </div>
      </main>
    );
  }

  return (
    <div style={{ minHeight: '100vh', display: 'flex', flexDirection: 'column' }}>
      <AppHeader
        activeTab={activeTab}
        selectedSlug={selectedSlug}
        session={session}
        onNavigate={navegarPara}
        onOpenAccount={() => setAccountDialogOpen(true)}
        onOpenSettings={() => setAccountSettingsOpen(true)}
        onLogout={sairDaConta}
      />

      <main className="main-container" key={sessionVersion}>
        {activeTab === 'home' && (
          <Home
            onViewDashboard={() => navegarPara('dashboard')}
          />
        )}

        {activeTab === 'dashboard' && (
          <Dashboard
            onSelectStats={selecionarEstatisticas}
          />
        )}

        {activeTab === 'stats' && selectedSlug && (
          <Suspense fallback={<PulseLoader label="Carregando analíticas..." />}>
            <LinkStats
              slug={selectedSlug}
              visitante={session.visitante}
              retencaoAnalyticsDias={session.retencaoAnalyticsDias}
              onBack={() => navegarPara('dashboard')}
            />
          </Suspense>
        )}

        {activeTab.startsWith('legal-') && (
          <LegalPage
            type={activeTab.slice('legal-'.length)}
            onBack={() => navegarPara('home')}
          />
        )}
      </main>

      <SiteFooter onNavigate={navegarPara} />

      {accountDialogOpen && (
        <AccountDialog
          onClose={fecharDialogoConta}
          onAuthenticated={atualizarContaAutenticada}
          resetToken={passwordResetToken}
        />
      )}
      {accountSettingsOpen && !session.visitante && (
        <AccountSettingsDialog
          email={session.email}
          onClose={() => setAccountSettingsOpen(false)}
          onSessionChanged={atualizarContaAutenticada}
        />
      )}
    </div>
  );
};

export default App;
