export const obterErroDominioPersonalizado = (value) => {
  const domain = value.trim();
  if (!domain) return null;

  if (domain.includes('://') || /[/:?#]/.test(domain)) {
    return 'Este campo cria o endereço curto. Para encurtar um vídeo ou página, cole a URL no campo principal. Aqui informe somente um domínio seu, como go.seusite.com, sem https:// ou caminhos.';
  }

  if (domain.length > 253 || !domain.includes('.') || /\s/.test(domain)) {
    return 'Informe um domínio válido que você controla, como go.seusite.com.';
  }

  return null;
};

export const normalizarDominioPersonalizado = (value) =>
  value.trim().replace(/\.$/, '').toLowerCase();
