# Envio de e-mail pela API da Locaweb (substitui o MailKit/SMTP)

1. GitHub Desktop: branch `develop`, sem alterações pendentes.
2. Extraia este zip DENTRO da pasta do projeto (onde está o SaaS.Cilios.csproj), sobrescrevendo
   (só troca Services/EmailService.cs).
3. Se você já tinha rodado `dotnet add package MailKit`, remova:  dotnet remove package MailKit
4. dotnet build
5. dotnet ef migrations add ContaSenhaEmail
6. Confira a migration: só 4 AddColumn em ConfiguracoesConta
   (EmailContato, ResetTokenExpiraEm, ResetTokenHash, SenhaHash). Qualquer outra coisa: não aplique.
7. Commit + push em develop.
8. Na VPS: deploy.sh teste, depois  bash configurar-email.sh teste  (scripts/configurar-email.sh).

Antes: gere um NOVO token no painel do SMTP Locaweb (o antigo foi exposto no chat) e confirme que o
domínio do remetente está autorizado lá (SPF/DKIM).
