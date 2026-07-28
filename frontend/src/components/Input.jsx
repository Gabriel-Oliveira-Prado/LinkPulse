import React from 'react';

export const Input = ({
  label,
  error,
  icon,
  style,
  className = '',
  ...props
}) => {
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-2)', width: '100%' }}>
      {label && (
        <label style={{ fontSize: '0.85rem', fontWeight: 600, color: 'var(--color-text-secondary)' }}>
          {label}
        </label>
      )}
      <div style={{ position: 'relative', display: 'flex', alignItems: 'center', width: '100%' }}>
        {icon && (
          <span style={{ position: 'absolute', left: 'var(--space-3)', color: 'var(--color-text-muted)', pointerEvents: 'none', display: 'flex', alignItems: 'center' }}>
            {icon}
          </span>
        )}
        <input
          style={{
            width: '100%',
            backgroundColor: 'var(--color-bg)',
            border: error ? '1px solid var(--color-danger)' : '1px solid var(--color-border)',
            borderRadius: 'var(--radius-main)',
            padding: icon ? 'var(--space-3) var(--space-4) var(--space-3) 40px' : 'var(--space-3) var(--space-4)',
            color: 'var(--color-text-primary)',
            fontSize: '0.925rem',
            fontFamily: 'var(--font-sans)',
            outline: 'none',
            transition: 'border-color 0.2s ease',
            ...style
          }}
          onFocus={(e) => {
            e.target.style.borderColor = 'var(--color-accent)';
            e.target.style.boxShadow = '0 0 0 2px var(--color-accent-border)';
          }}
          onBlur={(e) => {
            e.target.style.borderColor = error ? 'var(--color-danger)' : 'var(--color-border)';
            e.target.style.boxShadow = 'none';
          }}
          className={className}
          {...props}
        />
      </div>
      {error && (
        <span style={{ fontSize: '0.78rem', color: 'var(--color-danger)', fontWeight: 500 }}>
          {error}
        </span>
      )}
    </div>
  );
};