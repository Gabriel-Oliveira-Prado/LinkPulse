import React, { useEffect, useState, lazy, Suspense } from 'react';
import { PlusCircle, LayoutDashboard, BarChart2, LogOut, UserRound } from 'lucide-react';
import { Home } from './pages/Home.jsx';
import { Dashboard } from './pages/Dashboard.jsx';
import { Logo } from './components/Logo.jsx';
import { PulseLoader } from './components/PulseLoader.jsx';
import { Button } from './components/Button.jsx';
import { AccountDialog } from './components/AccountDialog.jsx';
import { api } from './lib/api.js';

const LinkStats = lazy(() => import('./pages/LinkStats.jsx').then(m => ({ default: m.LinkStats })));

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
  const [activeTab, setActiveTab] = useState('home');
  const [selectedSlug, setSelectedSlug] = useState(null);
  const [sessionState, setSessionState] = useState('checking');
  const [session, setSession] = useState({ isGuest: true, username: null });
  const [accountDialogOpen, setAccountDialogOpen] = useState(false);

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

  const handleSelectStats = (slug) => {
    setSelectedSlug(slug);
    setActiveTab('stats');
  };

  const handleAccountAuthenticated = async () => {
    const currentSession = await api.getSession();
    setSession(currentSession);
    setActiveTab('home');
    setSelectedSlug(null);
  };

  const handleLogout = async () => {
    try {
      await api.logout();
      const currentSession = await api.getSession();
      setSession(currentSession);
      setActiveTab('home');
      setSelectedSlug(null);
    } catch {
      setSessionState('error');
    }
  };

  if (sessionState === 'checking') {
    return (
      <main style={{ minHeight: '100vh', display: 'grid', placeItems: 'center' }}>
        <PulseLoader label="Preparando seu espaço..." />
      </main>
    );
  }

  if (sessionState === 'error') {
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
            onClick={() => { setActiveTab('home'); setSelectedSlug(null); }}
            tabIndex={1}
            style={{ background: 'none', border: 'none', cursor: 'pointer', padding: 0 }}
          >
            <Logo />
          </button>

          <nav style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-4)', overflowX: 'auto', maxWidth: '100%', WebkitOverflowScrolling: 'touch' }}>
            <NavLink
              active={activeTab === 'home'}
              onClick={() => { setActiveTab('home'); setSelectedSlug(null); }}
              icon={<PlusCircle size={16} />}
              tabIndex={2}
            >
              Novo link
            </NavLink>

            <NavLink
              active={activeTab === 'dashboard'}
              onClick={() => { setActiveTab('dashboard'); setSelectedSlug(null); }}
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
                  <span className="account-menu__username" title={session.username}>
                    {session.username}
                  </span>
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
            onViewDashboard={() => setActiveTab('dashboard')}
          />
        )}

        {activeTab === 'dashboard' && (
          <Dashboard onSelectStats={handleSelectStats} />
        )}

        {activeTab === 'stats' && selectedSlug && (
          <Suspense fallback={<PulseLoader label="Carregando analíticas..." />}>
            <LinkStats
              slug={selectedSlug}
              onBack={() => setActiveTab('dashboard')}
            />
          </Suspense>
        )}
      </main>

      <footer
        style={{
          borderTop: '1px solid var(--color-border)',
          padding: 'var(--space-4) var(--space-6)',
          textAlign: 'center',
          color: 'var(--color-text-muted)',
          fontSize: '0.8rem',
          fontFamily: 'var(--font-mono)'
        }}
      >
        LinkPulse · Encurtador de Links
      </footer>

      {accountDialogOpen && (
        <AccountDialog
          open
          onClose={() => setAccountDialogOpen(false)}
          onAuthenticated={handleAccountAuthenticated}
        />
      )}
    </div>
  );
};

export default App;
