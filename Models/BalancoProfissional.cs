namespace SaaS.Cilios.Models;

// Uma linha do "Por profissional" no Balanço Mensal. Profissional nula = atendimentos sem profissional definida.
public class BalancoProfissional
{
    public Profissional? Profissional { get; set; }
    public int Atendimentos { get; set; }
    public decimal Recebido { get; set; }
    public decimal AReceber { get; set; }
    public decimal Total => Recebido + AReceber;
}
