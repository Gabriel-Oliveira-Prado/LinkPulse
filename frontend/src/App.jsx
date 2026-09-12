import React, { useEffect, useState, lazy, Suspense } from 'react';
import { PlusCircle, LayoutDashboard, BarChart2, LogOut, Settings, UserRound } from 'lucide-react';
import { Home } from './pages/Home.jsx';
import { Dashboard } from './pages/Dashboard.jsx';
import { LegalPage } from './pages/LegalPage.jsx';
import { Logo } from './components/Logo.jsx';
import { PulseLoader } from './components/PulseLoader.jsx';
import { Button } from './components/Button.jsx';
import { AccountDialog } from './components/AccountDialog.jsx';
import { AccountSettingsDialog } from './components/AccountSettingsDialog.jsx';
import { api } from './lib/api.js';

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

const NavLink = ({ active, onClick, icon, children, tabIndex = 0 }) => (
  <button
    type="button"
    onClick={onClick}
    tabIndex={tabIndex}
    style={{
      display: 'inline-flex',
      alignItems: 'center',
      gap: 'var(--space-2)',
      padding: 'var(--space-2) 0',
      border: 'none',
      borderBottom: active ? '2px solid var(--color-accent)' : '2px solid transparent',
      backgroundColor: 'transparent',
      color: active ? 'var(--color-text-primary)' : 'var(--color-text-secondary)',
      fontWeight: 600,
      fontSize: '0.9rem',
      cursor: 'pointer',
      transition: 'color 0.15s ease, border-color 0.15s ease'
    }}
  >
    {icon}
    {children}
  </button>
);

export const App = () => {
  const [activeTab, setActiveTab] = useState(obterPaginaPeloCaminho);
  const [selectedSlug, setSelectedSlug] = useState(null);
  const [sessionState, setSessionState] = useState('checking');
  const [session, setSession] = useState({
    visitante: true,
    email: null,
    limiteLinks: null,
    retencaoAnalyticsDias: null
  });
  const [passwordResetToken, setPasswordResetToken] = useState(() =>
    new URLSearchParams(window.location.hash.slice(1)).get('resetToken') || '');
  const [accountDialogOpen, setAccountDialogOpen] = useState(() => Boolean(
    new URLSearchParams(window.location.hash.slice(1)).get('resetToken')));
  const [motivoDialogoConta, setMotivoDialogoConta] = useState(null);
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

  const abrirContaPorLimite = () => {
    setMotivoDialogoConta('Você pode manter até 3 links como visitante. Entre ou crie uma conta para continuar criando sem esse limite.');
    setAccountDialogOpen(true);
  };

  const atualizarContaAutenticada = async () => {
    const currentSession = await api.obterSessao();
    setSession(currentSession);
    if (passwordResetToken) {
      setPasswordResetToken('');
      window.history.replaceState({}, '', '/');
    }
    navegarPara('home');
  };

  const fecharDialogoConta = () => {
    setAccountDialogOpen(false);
    setMotivoDialogoConta(null);
    if (passwordResetToken) {
      setPasswordResetToken('');
      window.history.replaceState({}, '', '/');
    }
  };

  const sairDaConta = async () => {
    try {
      await api.sair();
      const currentSession = await api.obterSessao();
      setSession(currentSession);
      navegarPara('home');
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
      <header
        style={{
          borderBottom: '1px solid var(--color-border)',
          backgroundColor: 'var(--color-surface)',
          position: 'sticky',
          top: 0,
          zIndex: 100
        }}
      >
        <div className="header-container">
          <button
            type="button"
            onClick={() => navegarPara('home')}
            tabIndex={1}
            style={{ background: 'none', border: 'none', cursor: 'pointer', padding: 0 }}
          >
            <Logo />
          </button>

          <nav className="header-nav">
            <NavLink
              active={activeTab === 'home'}
              onClick={() => navegarPara('home')}
              icon={<PlusCircle size={16} />}
              tabIndex={2}
            >
              Novo link
            </NavLink>

            <NavLink
              active={activeTab === 'dashboard'}
              onClick={() => navegarPara('dashboard')}
              icon={<LayoutDashboard size={16} />}
              tabIndex={3}
            >
              Meus links
            </NavLink>

            {selectedSlug && activeTab === 'stats' && (
              <NavLink active icon={<BarChart2 size={16} />} tabIndex={4}>
                /{selectedSlug}
              </NavLink>
            )}

            <div className="account-menu">
              {session.visitante ? (
                <Button
                  variant="secondary"
                  size="sm"
                  icon={<UserRound size={15} />}
                  onClick={() => {
                    setMotivoDialogoConta(null);
                    setAccountDialogOpen(true);
                  }}
                >
                  Entrar
                </Button>
              ) : (
                <>
                  <Button
                    variant="secondary"
                    size="sm"
                    icon={<Settings size={15} />}
                    onClick={() => setAccountSettingsOpen(true)}
                    title={`Configurações de ${session.email}`}
                  >
                    <span className="account-menu__username">{session.email}</span>
                  </Button>
                  <Button
                    variant="ghost"
                    size="sm"
                    icon={<LogOut size={15} />}
                    onClick={sairDaConta}
                    title="Sair da conta e continuar como visitante"
                  >
                    Sair
                  </Button>
                </>
              )}
            </div>

          </nav>
        </div>
      </header>

      <main className="main-container">
        {activeTab === 'home' && (
          <Home
            visitante={session.visitante}
            limiteLinks={session.limiteLinks}
            onLimiteVisitanteAtingido={abrirContaPorLimite}
            onLinkCreated={() => { }}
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

      <footer className="site-footer">
        <span>LinkPulse · Encurtador de Links</span>
        <nav aria-label="Informações legais">
          <a href={LEGAL_PATHS.privacy} onClick={(event) => { event.preventDefault(); navegarPara('legal-privacy'); }}>
            Privacidade
          </a>
          <a href={LEGAL_PATHS.terms} onClick={(event) => { event.preventDefault(); navegarPara('legal-terms'); }}>
            Termos de Uso
          </a>
          <a href={LEGAL_PATHS.cookies} onClick={(event) => { event.preventDefault(); navegarPara('legal-cookies'); }}>
            Cookies
          </a>
        </nav>
      </footer>

      {accountDialogOpen && (
        <AccountDialog
          onClose={fecharDialogoConta}
          onAuthenticated={atualizarContaAutenticada}
          resetToken={passwordResetToken}
          motivo={motivoDialogoConta}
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
