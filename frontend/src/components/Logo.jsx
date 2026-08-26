import React from 'react';

/** Marca do produto. O símbolo referencia o mesmo SVG usado no favicon. */
export const Logo = ({ size = 'md' }) => {
  const compact = size === 'sm';

  return (
    <div className="brand-logo">
      <img
        src="/linkpulse-mark.svg"
        width={compact ? 27 : 35}
        height={compact ? 27 : 35}
        alt=""
        aria-hidden="true"
        className="brand-logo__mark"
      />
      <span
        className="brand-logo__wordmark"
        style={{ fontSize: compact ? '1.02rem' : '1.28rem' }}
      >
        LinkPulse
      </span>
    </div>
  );
};
