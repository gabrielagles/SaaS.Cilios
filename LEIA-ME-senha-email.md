# Trocar senha, esqueci a senha por e-mail e avisos por e-mail

1. No GitHub Desktop: branch `develop`, sem alterações pendentes.
2. Extraia este zip DENTRO da pasta do projeto (onde está o SaaS.Cilios.csproj), sobrescrevendo.
3. dotnet add package MailKit
4. dotnet build
5. dotnet ef migrations add ContaSenhaEmail
6. Confira a migration: só 4 AddColumn em ConfiguracoesConta
   (EmailContato, ResetTokenExpiraEm, ResetTokenHash, SenhaHash). Qualquer outra coisa: não aplique.
7. Commit (inclui o .csproj alterado pelo MailKit) e push.
