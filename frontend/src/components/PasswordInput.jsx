import React, { useState } from 'react';
import { Eye, EyeOff, LockKeyhole } from 'lucide-react';
import { Input } from './Input.jsx';

export const PasswordInput = ({ label, ...props }) => {
  const [visible, setVisible] = useState(false);

  return (
    <Input
      {...props}
      label={label}
      icon={<LockKeyhole size={17} />}
      type={visible ? 'text' : 'password'}
      suffix={(
        <button
          type="button"
          className="account-password-toggle"
          onClick={() => setVisible((current) => !current)}
          aria-label={visible ? 'Ocultar senha' : 'Mostrar senha'}
        >
          {visible ? <EyeOff size={16} /> : <Eye size={16} />}
        </button>
      )}
    />
  );
};
