import React, { useState } from 'react';
import { ArrowRight, Calendar, Check, Copy, ExternalLink, Folder, Globe, Link2, QrCode, Tag } from 'lucide-react';
import { api } from '../../lib/api.js';
import { normalizarDominioPersonalizado, obterErroDominioPersonalizado } from '../../lib/customDomains.js';
import { obterUrlCurta } from '../../lib/linkUrls.js';
import { showAlert, showToast } from '../../lib/swal.js';
import { Button } from '../Button.jsx';
import { Card } from '../Card.jsx';
import { Input } from '../Input.jsx';
import { QrCodeDialog } from '../QrCodeDialog.jsx';

export const LinkCreator = ({ onCreated, onViewDashboard }) => {
  const [originalUrl, setOriginalUrl] = useState('');
  const [customSlug, setCustomSlug] = useState('');
  const [expiresAt, setExpiresAt] = useState('');
  const [folder, setFolder] = useState('');
  const [tags, setTags] = useState('');
  const [customDomain, setCustomDomain] = useState('');
  const [showAdvanced, setShowAdvanced] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState(null);
  const [createdLink, setCreatedLink] = useState(null);
  const [copied, setCopied] = useState(false);
  const [showQrCode, setShowQrCode] = useState(false);

  const enviarFormulario = async (event) => {
    event.preventDefault();
    if (!originalUrl.trim()) return;

    const domainError = obterErroDominioPersonalizado(customDomain);
    if (domainError) {
      await showAlert({
        title: 'Confira o domínio personalizado',
        text: domainError,
        icon: 'info',
        confirmButtonText: 'Entendi'
      });
      return;
    }

    try {
      setLoading(true);
      setError(null);
      setCreatedLink(null);

      const payload = {
        urlOriginal: originalUrl.trim(),
        codigoPersonalizado: customSlug.trim() || undefined,
        expiraEm: expiresAt ? new Date(expiresAt).toISOString() : undefined,
        pasta: folder.trim() || undefined,
        etiquetas: tags.split(',').map((tag) => tag.trim()).filter(Boolean),
        dominioPersonalizado: customDomain
          ? normalizarDominioPersonalizado(customDomain)
          : undefined
      };

      const result = await api.criarLink(payload);
      setCreatedLink(result);
      setOriginalUrl('');
      setCustomSlug('');
      setExpiresAt('');
      setFolder('');
      setTags('');
      setCustomDomain('');
      setShowQrCode(false);
      setShowAdvanced(false);
      onCreated?.();
      showToast({ title: 'Link encurtado com sucesso!', icon: 'success' });
    } catch (err) {
      if (err.codigo === 'limite_links_visitante') {
        await showAlert({
          title: 'Limite de links atingido',
          text: `Como visitante, você pode manter até ${err.limite ?? 3} links. Exclua um link ou entre em uma conta para continuar.`,
          icon: 'warning',
          confirmButtonText: 'Entendi'
        });
        return;
      }

      setError(err.message || 'Ocorreu um erro ao encurtar o link.');
    } finally {
      setLoading(false);
    }
  };

  const copiarParaAreaTransferencia = async (url) => {
    try {
      await navigator.clipboard.writeText(url);
      setCopied(true);
      showToast({ title: 'Copiado para a área de transferência', icon: 'success' });
      setTimeout(() => setCopied(false), 2000);
    } catch {
      showToast({ title: 'Não foi possível copiar automaticamente', icon: 'error' });
    }
  };

  return (
    <section>
      <span className="home-section-label">→ novo redirecionamento</span>

      <Card className="link-creator-card" style={{ borderLeft: '3px solid var(--color-accent)' }}>
        <form className="link-creator-form" onSubmit={enviarFormulario}>
          <div className="link-creator-form__main">
            <div className="link-creator-form__url">
              <Input
                placeholder="Cole a URL completa aqui"
                value={originalUrl}
                onChange={(event) => setOriginalUrl(event.target.value)}
                icon={<Globe size={18} />}
                required
              />
            </div>
            <Button
              type="submit"
              isLoading={loading}
              icon={<Link2 size={18} />}
              size="lg"
              className="btn-responsive-submit"
            >
              Encurtar
            </Button>
          </div>

          <button
            className="link-creator-form__toggle"
            type="button"
            onClick={() => setShowAdvanced((visible) => !visible)}
          >
            {showAdvanced ? '− Ocultar opções' : '+ Personalizar slug, validade e organização'}
          </button>

          {showAdvanced && (
            <div className="link-creator-form__advanced">
              <Input
                label="Slug personalizado (opcional)"
                placeholder="meu-slug"
                value={customSlug}
                onChange={(event) => setCustomSlug(event.target.value)}
                icon={<Tag size={16} />}
              />
              <Input
                label="Expira em (opcional)"
                type="datetime-local"
                value={expiresAt}
                onChange={(event) => setExpiresAt(event.target.value)}
                icon={<Calendar size={16} />}
              />
              <Input
                label="Pasta (opcional)"
                placeholder="Campanhas"
                value={folder}
                onChange={(event) => setFolder(event.target.value)}
                icon={<Folder size={16} />}
                maxLength={80}
              />
              <Input
                label="Etiquetas (opcional)"
                placeholder="social, lançamento"
                value={tags}
                onChange={(event) => setTags(event.target.value)}
                icon={<Tag size={16} />}
                hint="Separe por vírgulas. Até 8 etiquetas."
              />
              <Input
                label="Domínio do link curto (opcional)"
                placeholder="go.seudominio.com"
                value={customDomain}
                onChange={(event) => setCustomDomain(event.target.value)}
                icon={<Globe size={16} />}
                maxLength={253}
                hint="Use um domínio que você controla, sem https://. O DNS e o HTTPS devem apontar para esta instalação do LinkPulse."
              />
            </div>
          )}

          {error && <div className="link-creator-form__error">{error}</div>}
        </form>

        {createdLink && (
          <div className="created-link">
            <span className="created-link__label">Pronto — seu link está ativo</span>
            <div className="created-link__content">
              <a className="created-link__url" href={obterUrlCurta(createdLink)} target="_blank" rel="noopener noreferrer">
                {obterUrlCurta(createdLink)}
                <ExternalLink size={16} />
              </a>
              <div className="created-link__actions">
                <Button
                  variant="primary"
                  size="sm"
                  onClick={() => copiarParaAreaTransferencia(obterUrlCurta(createdLink))}
                  icon={copied ? <Check size={16} /> : <Copy size={16} />}
                >
                  {copied ? 'Copiado' : 'Copiar'}
                </Button>
                <Button
                  variant="secondary"
                  size="sm"
                  onClick={() => setShowQrCode((visible) => !visible)}
                  icon={<QrCode size={16} />}
                >
                  QR Code
                </Button>
                {onViewDashboard && (
                  <Button variant="secondary" size="sm" onClick={onViewDashboard} icon={<ArrowRight size={16} />}>
                    Ver todos
                  </Button>
                )}
              </div>
            </div>
          </div>
        )}
      </Card>

      {showQrCode && createdLink && (
        <QrCodeDialog link={createdLink} onClose={() => setShowQrCode(false)} />
      )}
    </section>
  );
};
