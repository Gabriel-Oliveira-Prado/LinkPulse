import React, { useRef } from 'react';
import { Copy, Download, X } from 'lucide-react';
import { QRCodeSVG } from 'qrcode.react';
import { obterUrlQr } from '../lib/linkUrls.js';
import { showToast } from '../lib/swal.js';
import { Button } from './Button.jsx';
import { ModalShell } from './ModalShell.jsx';

export const QrCodeDialog = ({ link, onClose }) => {
  const svgRef = useRef(null);
  const qrUrl = obterUrlQr(link);

  const copiarUrlQr = async () => {
    try {
      await navigator.clipboard.writeText(qrUrl);
      showToast({ title: 'Link do QR Code copiado!', icon: 'success' });
    } catch {
      showToast({ title: 'Não foi possível copiar automaticamente', icon: 'error' });
    }
  };

  const baixarSvg = () => {
    if (!svgRef.current) return;

    const source = new XMLSerializer().serializeToString(svgRef.current);
    const blob = new Blob([`<?xml version="1.0" encoding="UTF-8"?>\n${source}`], {
      type: 'image/svg+xml;charset=utf-8'
    });
    const objectUrl = URL.createObjectURL(blob);
    const anchor = document.createElement('a');
    anchor.href = objectUrl;
    anchor.download = `linkpulse-${link.codigo}-qr.svg`;
    document.body.appendChild(anchor);
    anchor.click();
    anchor.remove();
    URL.revokeObjectURL(objectUrl);
    showToast({ title: 'QR Code baixado!', icon: 'success' });
  };

  return (
    <ModalShell onClose={onClose} labelledBy="qr-code-dialog-title">
      <div className="account-dialog__header">
        <div>
          <span className="account-dialog__eyebrow">QR Code rastreável</span>
          <h2 id="qr-code-dialog-title">/{link.codigo}</h2>
        </div>
        <button type="button" className="account-dialog__close" onClick={onClose} aria-label="Fechar">
          <X size={19} />
        </button>
      </div>

      <div className="qr-code-dialog__body">
        <div className="qr-code-panel">
          <QRCodeSVG
            ref={svgRef}
            value={qrUrl}
            size={208}
            level="M"
            marginSize={2}
            bgColor="#ffffff"
            fgColor="#17202a"
            title={`QR Code do link ${link.codigo}`}
          />
        </div>
        <code className="qr-code-dialog__url">{qrUrl}</code>
        <p>Acessos feitos por este QR serão separados dos acessos pelo link comum.</p>
      </div>

      <div className="qr-code-dialog__actions">
        <Button type="button" variant="secondary" icon={<Copy size={16} />} onClick={copiarUrlQr}>
          Copiar link do QR
        </Button>
        <Button type="button" icon={<Download size={16} />} onClick={baixarSvg}>
          Baixar SVG
        </Button>
      </div>
    </ModalShell>
  );
};
