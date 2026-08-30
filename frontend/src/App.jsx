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

const pageFromPath = () => {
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
  const [activeTab, setActiveTab] = useState(pageFromPath);
  const [selectedSlug, setSelectedSlug] = useState(null);
  const [sessionState, setSessionState] = useState('checking');
  const [session, setSession] = useState({ isGuest: true, email: null });
  const [passwordResetToken, setPasswordResetToken] = useState(() =>
    new URLSearchParams(window.location.hash.slice(1)).get('resetToken') || '');
  const [accountDialogOpen, setAccountDialogOpen] = useState(() => Boolean(
    new URLSearchParams(window.location.hash.slice(1)).get('resetToken')));
  const [accountSettingsOpen, setAccountSettingsOpen] = useState(false);

  useEffect(() => {
    let active = true;

    const initializeSession = async () => {
      try {
        await api.initializeSecurity();
        await api.ensureSession();
        const currentSession = await api.getSession();
        if (active) {
          setSession(currentSession);
          setSessionState('ready');
        }
      } catch {
        if (active) setSessionState('error');
      }
    };

    const handleUnauthorized = () => setSessionState('error');
    window.addEventListener('linkpulse:unauthorized', handleUnauthorized);
    initializeSession();

    return () => {
      active = false;
      window.removeEventListener('linkpulse:unauthorized', handleUnauthorized);
    };
  }, []);

  useEffect(() => {
    const handlePopState = () => {
      setActiveTab(pageFromPath());
      setSelectedSlug(null);
      window.scrollTo(0, 0);
    };

    window.addEventListener('popstate', handlePopState);
    return () => window.removeEventListener('popstate', handlePopState);
  }, []);

  useEffect(() => {
    const legalTitles = {
      'legal-privacy': 'Política de Privacidade — LinkPulse',
      'legal-terms': 'Termos de Uso — LinkPulse',
      'legal-cookies': 'Política de Cookies — LinkPulse'
    };

    document.title = legalTitles[activeTab] ?? 'LinkPulse — Encurtador de URL & Analytics';
  }, [activeTab]);

  const navigateTo = (tab) => {
    const legalType = tab.startsWith('legal-') ? tab.slice('legal-'.length) : null;
    const nextPath = legalType ? LEGAL_PATHS[legalType] : '/';

    if (window.location.pathname !== nextPath) {
      window.history.pushState({}, '', nextPath);
    }

    setActiveTab(tab);
    if (tab !== 'stats') setSelectedSlug(null);
    window.scrollTo(0, 0);
  };

  const handleSelectStats = (slug) => {
    if (window.location.pathname !== '/') {
      window.history.replaceState({}, '', '/');
    }
    setSelectedSlug(slug);
    setActiveTab('stats');
  };

  const handleAccountAuthenticated = async () => {
    const currentSession = await api.getSession();
    setSession(currentSession);
    if (passwordResetToken) {
      setPasswordResetToken('');
      window.history.replaceState({}, '', '/');
    }
    navigateTo('home');
  };

  const closeAccountDialog = () => {
    setAccountDialogOpen(false);
    if (passwordResetToken) {
      setPasswordResetToken('');
      window.history.replaceState({}, '', '/');
    }
  };

  const handleLogout = async () => {
    try {
      await api.logout();
      const currentSession = await api.getSession();
      setSession(currentSession);
      navigateTo('home');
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
            onClick={() => navigateTo('home')}
            tabIndex={1}
            style={{ background: 'none', border: 'none', cursor: 'pointer', padding: 0 }}
          >
            <Logo />
          </button>

          <nav className="header-nav">
            <NavLink
              active={activeTab === 'home'}
              onClick={() => navigateTo('home')}
              icon={<PlusCircle size={16} />}
              tabIndex={2}
            >
              Novo link
            </NavLink>

            <NavLink
              active={activeTab === 'dashboard'}
              onClick={() => navigateTo('dashboard')}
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
              {session.isGuest ? (
                <Button
                  variant="secondary"
                  size="sm"
                  icon={<UserRound size={15} />}
                  onClick={() => setAccountDialogOpen(true)}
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
                    onClick={handleLogout}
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
            onLinkCreated={() => { }}
            onViewDashboard={() => navigateTo('dashboard')}
          />
        )}

        {activeTab === 'dashboard' && (
          <Dashboard onSelectStats={handleSelectStats} />
        )}

        {activeTab === 'stats' && selectedSlug && (
          <Suspense fallback={<PulseLoader label="Carregando analíticas..." />}>
            <LinkStats
              slug={selectedSlug}
              onBack={() => navigateTo('dashboard')}
            />
          </Suspense>
        )}

        {activeTab.startsWith('legal-') && (
          <LegalPage
            type={activeTab.slice('legal-'.length)}
            onBack={() => navigateTo('home')}
          />
        )}
      </main>

      <footer className="site-footer">
        <span>LinkPulse · Encurtador de Links</span>
        <nav aria-label="Informações legais">
          <a href={LEGAL_PATHS.privacy} onClick={(event) => { event.preventDefault(); navigateTo('legal-privacy'); }}>
            Privacidade
          </a>
          <a href={LEGAL_PATHS.terms} onClick={(event) => { event.preventDefault(); navigateTo('legal-terms'); }}>
            Termos de Uso
          </a>
          <a href={LEGAL_PATHS.cookies} onClick={(event) => { event.preventDefault(); navigateTo('legal-cookies'); }}>
            Cookies
          </a>
        </nav>
      </footer>

      {accountDialogOpen && (
        <AccountDialog
          onClose={closeAccountDialog}
          onAuthenticated={handleAccountAuthenticated}
          resetToken={passwordResetToken}
        />
      )}
      {accountSettingsOpen && !session.isGuest && (
        <AccountSettingsDialog
          email={session.email}
          onClose={() => setAccountSettingsOpen(false)}
          onSessionChanged={handleAccountAuthenticated}
        />
      )}
    </div>
  );
};

export default App;
