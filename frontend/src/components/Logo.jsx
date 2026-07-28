import React from 'react';

/**
 * Marca do produto: um traço de pulso desenhado à mão + o nome em serifada.
 */
export const Logo = ({ size = 'md' }) => {
  const fontSize = size === 'sm' ? '1.05rem' : '1.3rem';
  const traceHeight = size === 'sm' ? 16 : 20;

  return (
    <div style={{ display: 'inline-flex', alignItems: 'center', gap: 'var(--space-2)' }}>
      <svg
        width={traceHeight * 2.2}
        height={traceHeight}
        viewBox="0 0 48 20"
        fill="none"
        aria-hidden="true"
      >
        <path
          d="M0 10 H12 L16 2 L22 18 L26 10 H36"
          stroke="var(--color-accent)"
          strokeWidth="2"
          strokeLinecap="round"
          strokeLinejoin="round"
        />
        <circle cx="36" cy="10" r="3" fill="var(--color-accent)" />
      </svg>
      <span
        style={{
          fontFamily: 'var(--font-display)',
          fontStyle: 'italic',
          fontWeight: 600,
          fontSize,
          color: 'var(--color-text-primary)',
          letterSpacing: '-0.01em'
        }}
      >
        LinkPulse
      </span>
    </div>
  );
};