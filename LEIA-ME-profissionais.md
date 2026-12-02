# Profissionais + página de agendamento nova

## O que mudou
- **Painel → Profissionais** (menu novo): cadastrar nome, especialidade, foto, ordem, quais serviços ela faz
  (nenhum marcado = faz todos) e se aparece no site.
- **/agendar** virou uma página de entrada: logo/foto do estúdio, nome, ícones de WhatsApp e Instagram
  e os cards das profissionais. Fluxo: profissional → serviço → dia → horário → confirmação.
- **Cada profissional tem a própria agenda**: duas clientes podem marcar o mesmo horário com profissionais diferentes.
  Agendamentos antigos (sem profissional) continuam ocupando o horário de todas, por segurança.
- **Novo agendamento / Editar** no painel: campo "Profissional" (opcional).
- **Horários → Regras**: campo Instagram (ao lado do WhatsApp).
- Sem profissionais ativas, /agendar funciona como antes (direto nos serviços).

## Banco
Migration nova: `20261202002658_Profissionais` (já está no zip). Ela só adiciona:
tabelas `Profissionais` e `ProfissionalServicos`, coluna `Agendamentos.ProfissionalId` e `ConfiguracoesAgenda.Instagram`.
O app aplica sozinho ao iniciar (`db.Database.Migrate()` no Program.cs). Não precisa rodar `dotnet ef`.

## Como aplicar
1. GitHub Desktop: branch `develop`, sem alterações pendentes. Extraia o zip dentro da pasta `SaaS.Cilios` (a do Program.cs), sobrescrevendo.
2. `dotnet build` → commit → push em `develop` → `deploy.sh teste`.
3. No teste: Horários → preencher WhatsApp e Instagram → Profissionais → cadastrar com foto → abrir /agendar.

## Atenção na VPS
As fotos ficam em `wwwroot/uploads/profissionais/`. Confirme que o `deploy.sh` não apaga a pasta `wwwroot/uploads`
(a foto de perfil da Conta já fica nela, então provavelmente já está preservada).
