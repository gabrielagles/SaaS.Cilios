using System.Globalization;
using SaaS.Cilios.Models;

namespace SaaS.Cilios.Services;

// Formulário da semana (dias, 1º e 2º período): usado no horário do estúdio e no horário próprio de cada profissional.
public static class SemanaHorarios
{
    // Ordem exibida na tela: segunda a domingo (0 = domingo no DayOfWeek do .NET)
    public static readonly int[] OrdemDias = { 1, 2, 3, 4, 5, 6, 0 };
    private static readonly string[] NomesDias =
        { "Domingo", "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado" };

    // Converte o formulário em períodos. Devolve o erro (para a tela) quando algo está inválido.
    public static (List<HorarioFuncionamento> Periodos, string? Erro) Ler(SemanaForm semana, int? profissionalId)
    {
        var novos = new List<HorarioFuncionamento>();

        foreach (var d in semana.Dias)
        {
            if (!d.Ativo) continue;
            var dia = Math.Clamp(d.DiaSemana, 0, 6);
            var nome = NomesDias[dia];

            if (!(TentarHora(d.Inicio1, out var i1) && TentarHora(d.Fim1, out var f1) && i1 < f1))
                return (novos, nome + ": informe o início e o fim do atendimento (o início precisa ser antes do fim).");
            novos.Add(new HorarioFuncionamento { DiaSemana = dia, Inicio = i1, Fim = f1, ProfissionalId = profissionalId });

            var temSegundo = !string.IsNullOrWhiteSpace(d.Inicio2) || !string.IsNullOrWhiteSpace(d.Fim2);
            if (!temSegundo) continue;

            if (!(TentarHora(d.Inicio2, out var i2) && TentarHora(d.Fim2, out var f2) && i2 < f2))
                return (novos, nome + ": o segundo período está incompleto ou com o início depois do fim.");
            if (i2 < f1)
                return (novos, nome + ": o segundo período precisa começar depois do fim do primeiro.");
            novos.Add(new HorarioFuncionamento { DiaSemana = dia, Inicio = i2, Fim = f2, ProfissionalId = profissionalId });
        }

        return (novos, null);
    }

    // Monta o formulário a partir do que está salvo. Sem nada salvo, usa "sugestao" (ou seg–sáb, 9h–18h).
    public static List<DiaHorarioForm> ParaFormulario(List<HorarioFuncionamento> salvos, List<HorarioFuncionamento>? sugestao = null)
    {
        var fonte = salvos.Any() ? salvos : (sugestao ?? new());
        var lista = new List<DiaHorarioForm>();

        foreach (var dia in OrdemDias)
        {
            var form = new DiaHorarioForm { DiaSemana = dia, Inicio1 = "09:00", Fim1 = "18:00" };

            if (!fonte.Any())
            {
                form.Ativo = dia != 0;   // nada configurado: segunda a sábado
            }
            else
            {
                var periodos = fonte.Where(h => h.DiaSemana == dia).OrderBy(h => h.Inicio).ToList();
                form.Ativo = periodos.Any();
                if (periodos.Count > 0) { form.Inicio1 = Hora(periodos[0].Inicio); form.Fim1 = Hora(periodos[0].Fim); }
                if (periodos.Count > 1) { form.Inicio2 = Hora(periodos[1].Inicio); form.Fim2 = Hora(periodos[1].Fim); }
            }
            lista.Add(form);
        }
        return lista;
    }

    // Resumo curto para listas, ex.: "Seg a Sex 09:00–18:00 · Sáb 09:00–14:00".
    public static string Resumo(List<HorarioFuncionamento> periodos)
    {
        if (!periodos.Any()) return "Sem dias de atendimento";
        var curtos = new[] { "Dom", "Seg", "Ter", "Qua", "Qui", "Sex", "Sáb" };
        var porDia = OrdemDias
            .Select(d => (Dia: d, Texto: string.Join(" e ", periodos.Where(p => p.DiaSemana == d).OrderBy(p => p.Inicio)
                .Select(p => $"{Hora(p.Inicio)}–{Hora(p.Fim)}"))))
            .Where(x => x.Texto != "")
            .ToList();

        // junta dias seguidos com o mesmo horário
        var partes = new List<string>();
        for (int i = 0; i < porDia.Count;)
        {
            int j = i;
            while (j + 1 < porDia.Count && porDia[j + 1].Texto == porDia[i].Texto &&
                   Array.IndexOf(OrdemDias, porDia[j + 1].Dia) == Array.IndexOf(OrdemDias, porDia[j].Dia) + 1) j++;
            var dias = i == j ? curtos[porDia[i].Dia] : $"{curtos[porDia[i].Dia]} a {curtos[porDia[j].Dia]}";
            partes.Add($"{dias} {porDia[i].Texto}");
            i = j + 1;
        }
        return string.Join(" · ", partes);
    }

    public static string Hora(TimeSpan t) => $"{(int)t.TotalHours:00}:{t.Minutes:00}";

    public static bool TentarHora(string? texto, out TimeSpan hora)
    {
        hora = default;
        if (string.IsNullOrWhiteSpace(texto)) return false;
        return TimeSpan.TryParseExact(texto.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out hora);
    }
}
