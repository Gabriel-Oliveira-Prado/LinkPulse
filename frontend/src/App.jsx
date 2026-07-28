import React, { useState, lazy, Suspense } from 'react';
import { PlusCircle, LayoutDashboard, BarChart2 } from 'lucide-react';
import { Home } from './pages/Home.jsx';
import { Dashboard } from './pages/Dashboard.jsx';
import { Logo } from './components/Logo.jsx';
import { PulseLoader } from './components/PulseLoader.jsx';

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

  const handleSelectStats = (slug) => {
    setSelectedSlug(slug);
    setActiveTab('stats');
  };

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
    </div>
  );
};

export default App;