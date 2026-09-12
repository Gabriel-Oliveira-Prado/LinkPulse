export function atingiuLimiteLinksVisitante(visitante, totalLinks, limiteLinks) {
  return visitante &&
    Number.isInteger(limiteLinks) &&
    limiteLinks > 0 &&
    Number(totalLinks) >= limiteLinks;
}
