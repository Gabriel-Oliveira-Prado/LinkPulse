import React from 'react';

export const PulseLoader = ({ label = 'Carregando...', height = 80 }) => {
  return (
    <div
      style={{
        display: 'flex',
        flexDirection: 'column',
        alignItems: 'center',
        justifyContent: 'center',
        gap: 'var(--space-3)',
        padding: 'var(--space-8) var(--space-4)',
        minHeight: height
      }}
      role="status"
      aria-live="polite"
    >
      <div style={{ position: 'relative', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
        <svg
          width="80"
          height="32"
          viewBox="0 0 80 32"
          fill="none"
          aria-hidden="true"
        >
          {/* Trilha do pulso em cinza claro */}
          <path
            d="M4 16 H24 L30 4 L38 28 L44 16 H76"
            stroke="var(--color-border)"
            strokeWidth="2.5"
            strokeLinecap="round"
            strokeLinejoin="round"
          />
          {/* Traço de pulso animado em azul navy */}
          <path
            d="M4 16 H24 L30 4 L38 28 L44 16 H76"
            stroke="var(--color-accent)"
            strokeWidth="2.5"
            strokeLinecap="round"
            strokeLinejoin="round"
            strokeDasharray="140"
            style={{
              animation: 'pulse-trace 1.4s ease-in-out infinite'
            }}
          />
          {/* Ponto reluzente na ponta do pulso */}
          <circle
            cx="76"
            cy="16"
            r="3.5"
            fill="var(--color-accent)"
            style={{
              animation: 'fade-up 1.4s infinite alternate'
            }}
          />
        </svg>
      </div>
      {label && (
        <span style={{ fontSize: '0.85rem', color: 'var(--color-text-secondary)', fontWeight: 500, fontFamily: 'var(--font-sans)' }}>
          {label}
        </span>
      )}
    </div>
  );
};