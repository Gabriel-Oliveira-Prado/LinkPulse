import React from 'react';
import { ArrowLeft, Cookie, FileText, ShieldCheck } from 'lucide-react';
import { Button } from '../components/Button.jsx';

const CONTROLLER_NAME = 'Gabriel Oliveira';
const CONTACT_URL = 'https://github.com/Gabriel-Oliveira-Prado';
const LAST_UPDATED = '30 de agosto de 2026';

const LegalHeader = ({ eyebrow, title, description, icon, onBack }) => (
  <header className="legal-page__header">
    <Button type="button" variant="ghost" size="sm" icon={<ArrowLeft size={15} />} onClick={onBack}>
      Voltar ao LinkPulse
    </Button>
    <div className="legal-page__title-row">
      <span className="legal-page__icon" aria-hidden="true">{icon}</span>
      <div>
        <span className="legal-page__eyebrow">{eyebrow}</span>
        <h1>{title}</h1>
      </div>
    </div>
    <p className="legal-page__lead">{description}</p>
    <p className="legal-page__updated">Última atualização: {LAST_UPDATED}</p>
  </header>
);

const ContactLink = () => (
  <a href={CONTACT_URL} target="_blank" rel="noreferrer">perfil público do responsável no GitHub</a>
);

const PrivacyPolicy = ({ onBack }) => (
  <article className="legal-page">
    <LegalHeader
      eyebrow="Privacidade e LGPD"
      title="Política de Privacidade"
      description="Como o LinkPulse coleta, utiliza, protege, conserva e elimina dados relacionados ao serviço."
      icon={<ShieldCheck size={24} />}
      onBack={onBack}
    />

    <div className="legal-page__notice">
      O cadastro é opcional. Como visitante, você pode manter até três links por sessão, administrá-los e consultar suas análises por até 180 dias.
    </div>

    <section>
      <h2>1. Controlador e contato</h2>
      <p>
        O LinkPulse é um projeto de portfólio mantido por <strong>{CONTROLLER_NAME}</strong>, responsável pelas decisões
        sobre o tratamento descrito nesta política. Para dúvidas ou solicitações relacionadas à privacidade, utilize o{' '}
        <ContactLink />. Não publique senhas, códigos de recuperação ou outros dados confidenciais em issues públicas.
      </p>
    </section>

    <section>
      <h2>2. Dados tratados</h2>
      <div className="legal-table-wrap">
        <table className="legal-table">
          <thead><tr><th>Categoria</th><th>Dados</th><th>Quando</th></tr></thead>
          <tbody>
            <tr><td>Sessão</td><td>Identificador aleatório protegido e token antifalsificação</td><td>Em todo acesso ao serviço</td></tr>
            <tr><td>Conta opcional</td><td>E-mail, hash da senha e hash do código de recuperação</td><td>Somente ao criar uma conta</td></tr>
            <tr><td>Recuperação por e-mail</td><td>E-mail e link temporário de redefinição</td><td>Somente quando a recuperação é solicitada e o provedor está configurado</td></tr>
            <tr><td>Links</td><td>URL de destino, slug, pasta, etiquetas, domínio e datas</td><td>Ao criar ou editar um link</td></tr>
            <tr><td>Analytics mínimo</td><td>Horário, origem do referenciador, canal QR/link e categoria do dispositivo</td><td>Ao acessar um link curto</td></tr>
          </tbody>
        </table>
      </div>
      <p>
        O LinkPulse não persiste endereço IP, User-Agent completo, caminho, consulta ou fragmento do referenciador.
        Também não solicita nome civil, CPF ou telefone para criar uma conta.
      </p>
    </section>

    <section>
      <h2>3. Finalidades e fundamentos</h2>
      <ul>
        <li>prestar as funções de encurtamento, gerenciamento, recuperação de conta e estatísticas;</li>
        <li>proteger sessões, impedir falsificação de requisições, fraude e abuso;</li>
        <li>manter analytics mínimos para que o criador compreenda o uso dos próprios links;</li>
        <li>cumprir obrigação legal, ordem válida ou exercer direitos, quando aplicável.</li>
      </ul>
      <p>
        Conforme o contexto, o tratamento se apoia na execução dos Termos de Uso, no legítimo interesse estritamente
        necessário à segurança e às estatísticas mínimas, e no cumprimento de obrigações legais. O consentimento não é
        usado como condição artificial para cookies indispensáveis ao funcionamento.
      </p>
    </section>

    <section>
      <h2>4. Cookies e armazenamento no navegador</h2>
      <p>
        São usados apenas os cookies técnicos <code>LinkPulse.AnonymousSession</code> e <code>LinkPulse.Antiforgery</code>.
        Eles mantêm a sessão e protegem operações de escrita. Não há cookies publicitários, rastreadores de terceiros nem
        uso de <code>localStorage</code> para conceder acesso. Consulte a Política de Cookies no rodapé.
      </p>
    </section>

    <section>
      <h2>5. Retenção e eliminação</h2>
      <ul>
        <li>analytics de visitante: até 180 dias por padrão, com limpeza automática;</li>
        <li>analytics de conta: sem expiração automática enquanto o link e a conta existirem;</li>
        <li>links e conta: até a exclusão pelo usuário ou encerramento justificado do serviço;</li>
        <li>sessão visitante: cookie renovável de até 365 dias; sessão de conta: até 30 dias;</li>
        <li>backups locais, quando habilitados: rotação configurável e acesso restrito ao operador.</li>
      </ul>
      <p>Exclusões podem permanecer temporariamente em backups até a próxima rotação segura.</p>
    </section>

    <section>
      <h2>6. Compartilhamento e transferências</h2>
      <p>
        O LinkPulse não vende dados. Informações podem ser processadas por provedores técnicos de hospedagem, banco,
        rede ou observabilidade escolhidos para a implantação, apenas na medida necessária, ou fornecidas em razão de
        obrigação legal. A implantação pública deve identificar seus provedores e a localização do tratamento.
      </p>
    </section>

    <section>
      <h2>7. Direitos do titular</h2>
      <p>
        Você pode solicitar confirmação, acesso, correção, informação, oposição, anonimização, bloqueio, portabilidade ou
        eliminação, quando aplicável. No próprio produto é possível exportar links em CSV, apagar links e analytics e
        excluir permanentemente uma conta. Solicitações adicionais são gratuitas e podem ser feitas pelo canal indicado
        na seção 1, após verificação proporcional da identidade para proteger a conta.
      </p>
    </section>

    <section>
      <h2>8. Segurança</h2>
      <p>
        São aplicadas sessões HttpOnly, SameSite, HTTPS em ambientes publicados, proteção antifalsificação, limitação de
        requisições, senhas com hash, isolamento por proprietário, RLS no PostgreSQL, retenção e bloqueio de caminhos
        sensíveis. Nenhum sistema é infalível; incidentes relevantes serão avaliados e tratados conforme a legislação.
      </p>
    </section>

    <section>
      <h2>9. Crianças e adolescentes</h2>
      <p>
        O serviço não é direcionado especificamente a crianças e não solicita idade. Responsáveis não devem permitir o
        envio de dados de menores ou a criação de links que os exponham sem observar as proteções legais aplicáveis.
      </p>
    </section>

    <section>
      <h2>10. Alterações desta política</h2>
      <p>
        Mudanças materiais serão publicadas nesta página com nova data de atualização. A versão aplicável sempre estará
        disponível no rodapé do LinkPulse.
      </p>
    </section>
  </article>
);

const TermsOfUse = ({ onBack }) => (
  <article className="legal-page">
    <LegalHeader
      eyebrow="Regras do serviço"
      title="Termos de Uso"
      description="Condições para usar o LinkPulse de forma segura, responsável e compatível com a lei."
      icon={<FileText size={24} />}
      onBack={onBack}
    />

    <section>
      <h2>1. Aceitação e natureza do projeto</h2>
      <p>
        Ao utilizar o LinkPulse, você concorda com estes Termos e com a Política de Privacidade. O LinkPulse é um projeto
        de portfólio, oferecido gratuitamente e sem promessa de disponibilidade comercial ou continuidade permanente.
        Caso não concorde, não utilize o serviço.
      </p>
    </section>

    <section>
      <h2>2. Uso sem conta e conta opcional</h2>
      <p>
        O cadastro não é obrigatório. Links de visitantes ficam associados ao cookie protegido daquele navegador. Cada
        sessão visitante pode manter até três links; excluir um deles libera uma vaga, e suas análises ficam disponíveis
        por até 180 dias. A conta opcional permite criar mais links, preservar o histórico sem expiração automática e
        recuperar os links em outro navegador. Você é responsável por proteger senha e código de recuperação e por
        encerrar sessões em dispositivos que não controla.
      </p>
    </section>

    <section>
      <h2>3. Responsabilidade pelos links</h2>
      <p>
        Você declara ter direito de compartilhar a URL informada e responde pelo destino, conteúdo, legalidade, finalidade
        e pessoas atingidas. Não insira dados confidenciais ou pessoais desnecessários em URLs, slugs, pastas ou etiquetas.
      </p>
    </section>

    <section>
      <h2>4. Usos proibidos</h2>
      <p>É proibido utilizar o LinkPulse para:</p>
      <ul>
        <li>phishing, malware, fraude, roubo de credenciais, spam ou engenharia social;</li>
        <li>conteúdo ilegal, discriminatório, violento ou que viole direitos autorais, imagem ou privacidade;</li>
        <li>encobrir destinos maliciosos, contornar bloqueios, atacar sistemas ou testar terceiros sem autorização;</li>
        <li>coletar dados pessoais sem fundamento e transparência adequados;</li>
        <li>sobrecarregar, automatizar abusivamente, explorar vulnerabilidades ou interferir no serviço.</li>
      </ul>
    </section>

    <section>
      <h2>5. Moderação, suspensão e exclusão</h2>
      <p>
        Links ou contas podem ser desativados ou removidos quando houver indício razoável de abuso, risco, violação destes
        Termos, ordem válida ou necessidade de proteger terceiros e a infraestrutura. Quando viável, o responsável poderá
        ser informado. Conteúdo manifestamente ilícito pode ser preservado somente quando exigido por lei.
      </p>
    </section>

    <section>
      <h2>6. Disponibilidade e limitações</h2>
      <p>
        O serviço pode sofrer indisponibilidade, manutenção, perda de domínio, mudanças ou encerramento. Não use links do
        projeto como única rota para conteúdo crítico. Dentro dos limites legais, não há garantia de resultado, audiência,
        permanência do slug ou ausência absoluta de falhas.
      </p>
    </section>

    <section>
      <h2>7. Propriedade intelectual</h2>
      <p>
        O código do LinkPulse segue a licença publicada no repositório. Marcas, conteúdos e URLs de terceiros pertencem aos
        respectivos titulares. Estes Termos não transferem direitos sobre conteúdo de terceiros nem autorizam seu uso.
      </p>
    </section>

    <section>
      <h2>8. Privacidade</h2>
      <p>
        O tratamento de dados segue a Política de Privacidade e a Política de Cookies. Você deve ler esses documentos antes
        de inserir informações de terceiros em uma URL ou utilizar analytics para uma finalidade própria.
      </p>
    </section>

    <section>
      <h2>9. Alterações e encerramento</h2>
      <p>
        Estes Termos podem ser atualizados para refletir mudanças legais, técnicas ou do serviço. Alterações materiais serão
        identificadas pela data no topo. O serviço pode ser encerrado, preferencialmente com aviso quando isso for viável.
      </p>
    </section>

    <section>
      <h2>10. Lei aplicável e contato</h2>
      <p>
        Aplicam-se as leis da República Federativa do Brasil. Dúvidas e relatos de abuso podem ser encaminhados pelo{' '}
        <ContactLink />. As partes devem buscar uma solução direta e de boa-fé antes de outras medidas cabíveis.
      </p>
    </section>
  </article>
);

const CookiePolicy = ({ onBack }) => (
  <article className="legal-page">
    <LegalHeader
      eyebrow="Transparência técnica"
      title="Política de Cookies"
      description="Quais cookies existem, por que são necessários e por quanto tempo permanecem."
      icon={<Cookie size={24} />}
      onBack={onBack}
    />

    <div className="legal-page__notice">
      O LinkPulse não usa cookies de publicidade, perfil comportamental ou analytics de terceiros.
    </div>

    <section>
      <h2>1. Cookies utilizados</h2>
      <div className="legal-table-wrap">
        <table className="legal-table">
          <thead><tr><th>Cookie</th><th>Finalidade</th><th>Duração</th><th>Categoria</th></tr></thead>
          <tbody>
            <tr>
              <td><code>LinkPulse.AnonymousSession</code></td>
              <td>Autenticar o proprietário anônimo ou a conta e isolar seus links</td>
              <td>Até 365 dias para visitante ou 30 dias para conta, com renovação</td>
              <td>Estritamente necessário</td>
            </tr>
            <tr>
              <td><code>LinkPulse.Antiforgery</code></td>
              <td>Impedir que outro site envie operações em seu nome</td>
              <td>Sessão do navegador</td>
              <td>Segurança / necessário</td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>

    <section>
      <h2>2. Por que não há botão “rejeitar”</h2>
      <p>
        Os dois cookies são indispensáveis para reconhecer quais links pertencem ao navegador e proteger operações de
        criação, edição e exclusão. Desativá-los impede o funcionamento seguro. Por isso, eles não são apresentados como
        uma escolha de marketing nem dependem de consentimento forçado.
      </p>
    </section>

    <section>
      <h2>3. Analytics de cliques</h2>
      <p>
        A contagem de acesso aos links ocorre no servidor e não cria um cookie no navegador do visitante do link curto.
        O evento é minimizado e deixa de ser registrado quando o navegador envia <code>DNT: 1</code> ou{' '}
        <code>Sec-GPC: 1</code>. O QR Code contém apenas a marca <code>source=qr</code> para separar esse canal do link
        comum.
      </p>
    </section>

    <section>
      <h2>4. Controle pelo navegador</h2>
      <p>
        Você pode apagar ou bloquear cookies nas configurações do navegador. Ao removê-los, uma nova sessão visitante será
        criada e os links da sessão anterior podem deixar de aparecer, salvo se já estiverem vinculados a uma conta.
      </p>
    </section>

    <section>
      <h2>5. Tecnologias não utilizadas</h2>
      <p>
        O LinkPulse não utiliza <code>localStorage</code> ou <code>sessionStorage</code> para autenticação, não carrega
        rastreadores publicitários e não depende de fontes externas para renderizar a interface.
      </p>
    </section>
  </article>
);

export const LegalPage = ({ type, onBack }) => {
  if (type === 'terms') return <TermsOfUse onBack={onBack} />;
  if (type === 'cookies') return <CookiePolicy onBack={onBack} />;
  return <PrivacyPolicy onBack={onBack} />;
};
