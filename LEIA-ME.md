# Nome da marca por configuração (App:Nome) + manifest dinâmico

1. Branch `develop`, sem alterações pendentes. Extraia dentro da pasta do projeto, sobrescrevendo.
2. APAGUE o arquivo wwwroot/manifest.json (agora o /manifest.json é gerado pelo Program.cs;
   se o arquivo ficar, ele tem prioridade e o nome não muda).
3. dotnet build  → commit → push em develop.
4. VPS: deploy.sh teste ; depois configurar-marca.sh teste (scripts/configurar-marca.sh, mesmo procedimento do configurar-email.sh).

Chaves em appsettings.Production.json (seção App): Nome, NomeCurto, Subtitulo, TituloLogin.
Para a Rafaela em produção: Nome "Rafaela Lavieri Beauty", Subtitulo "Studio", TituloLogin "BEAUTY BOSS".
Sem configurar, o app mostra "Agenda" / "ACESSO".
