# Novo visual (rosa, creme e azul) + cor por cliente

## O que mudou
- `wwwroot/css/tema.css` (novo): cores, fontes e raios. É o único lugar com valores de cor.
- `wwwroot/css/beauty-theme.css`: refatorado para usar esses tokens. Sem degradês, sem sombras, só dois raios de borda.
- Calendário do painel, tela do dia, Home (lista de hoje) e escolha de data da página pública redesenhados.
- Fontes (Bricolage Grotesque, Figtree, Alex Brush) e Bootstrap agora são servidos pelo próprio site
  (`wwwroot/fonts`, `wwwroot/lib`). Nenhum acesso a Google ou CDN: a IP da cliente não sai do servidor.
- Conta → "Cor da agenda": 7 cores prontas + cor livre, com prévia. Fica no banco (`ConfiguracaoConta.CorPrincipal`).
  Sem escolha = rosa padrão #FC3B7F.
- A cor é validada no servidor (`TemaCor`): só #RRGGBB, e não pode ser clara demais sobre o creme.
  O texto sobre a cor e a versão para links são calculados para dar contraste mínimo de 4,5:1.
- `Servico.Cor` agora também só aceita #RRGGBB; as views passam a cor por `CorHelper.Seguro` (fecha injeção de CSS).
- Corrigido: no CSS havia texto de terminal colado (`overflow: bind 'set enable-bracketed-paste off'`)
  no lugar de `overflow: hidden`.

## Como aplicar
1. GitHub Desktop: branch `develop`, sem alterações pendentes. Extraia o zip dentro da pasta do projeto, sobrescrevendo.
2. `dotnet build`
3. `dotnet ef migrations add CorPrincipal`
   Confira: UMA só `AddColumn` (CorPrincipal, string nullable, tamanho 7) em `ConfiguracoesConta`. Mais nada.
4. Commit e push em `develop`. Depois `deploy.sh teste`.
5. No teste: Conta → escolher uma cor → Salvar → sair e entrar de novo: a cor deve continuar.
   Confira também: calendário, dia, Home, página pública (/agendar) e a tela de Serviços.

## Atenção
- O iPhone guarda o CSS e as fontes em cache. Se o visual antigo aparecer, feche o app e abra de novo
  (o service worker foi para a versão v4).
- A cor do ícone da tela inicial e a do status bar (azul) não mudam por cliente.
