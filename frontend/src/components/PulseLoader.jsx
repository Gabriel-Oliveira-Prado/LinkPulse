import React from 'react';
import { Logo } from './Logo.jsx';

export const PulseLoader = ({ label = 'Carregando...', height = 80 }) => {
  const compact = height <= 48;

  return (
    <div
      className={`brand-loader${compact ? ' brand-loader--compact' : ''}`}
      style={{ minHeight: height }}
      role="status"
      aria-live="polite"
    >
      <div className="brand-loader__identity" aria-hidden="true">
        <Logo size={compact ? 'sm' : 'md'} />
      </div>
      <div className="brand-loader__track" aria-hidden="true">
        <span />
      </div>
      {label && (
        <span className="brand-loader__label">
          {label}
        </span>
      )}
    </div>
  );
};
