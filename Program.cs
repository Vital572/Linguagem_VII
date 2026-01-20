using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;

namespace SistemaGestaoAgua
{
    #region Classes Base e Modelos

    public class OperacaoCanceladaException : Exception { }

    // Classe Pessoa - Representa o responsavel pela familia
    public class Pessoa
    {
        public string Nome { get; private set; }
        public string BI { get; private set; }
        public string Telefone { get; private set; }

        public Pessoa(string nome, string bi, string telefone)
        {
            if (string.IsNullOrWhiteSpace(nome))
                throw new ArgumentException("Nome nao pode ser vazio.");
            if (string.IsNullOrWhiteSpace(bi))
                throw new ArgumentException("BI nao pode ser vazio.");

            Nome = nome;
            BI = bi;
            Telefone = telefone;
        }

        public override string ToString()
        {
            return string.Format("{0} ({1})", Nome, BI);
        }
    }

    // Classe Familia - Representa uma familia registada
    public class Familia
    {
        public string Id { get; private set; }
        public Pessoa Responsavel { get; private set; }
        public int NumeroMembros { get; private set; }
        public string Endereco { get; private set; }
        public DateTime DataRegisto { get; private set; }
        public double ConsumoMedioDiario { get; set; }

        public Familia(string id, Pessoa responsavel, int numeroMembros, string endereco, double consumoMedio)
        {
            if (numeroMembros <= 0)
                throw new ArgumentException("Numero de membros deve ser maior que zero.");

            Id = id;
            Responsavel = responsavel;
            NumeroMembros = numeroMembros;
            Endereco = endereco;
            DataRegisto = DateTime.Now;
            ConsumoMedioDiario = consumoMedio;
        }

        public string ToFileString()
        {
            // ID|Nome|BI|Tel|Membros|Endereco|DataTicks|ConsumoMedio
            return string.Format("{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}",
                Id, Responsavel.Nome, Responsavel.BI, Responsavel.Telefone,
                NumeroMembros, Endereco, DataRegisto.Ticks, 
                ConsumoMedioDiario.ToString(CultureInfo.InvariantCulture));
        }

        public static Familia FromFileString(string linha)
        {
            var partes = linha.Split('|');
            var responsavel = new Pessoa(partes[1], partes[2], partes[3]);
            
            long ticks = partes.Length > 6 ? long.Parse(partes[6]) : DateTime.Now.Ticks;
            double consumo = partes.Length > 7 ? double.Parse(partes[7], CultureInfo.InvariantCulture) : 50.0;

            return new Familia(partes[0], responsavel, int.Parse(partes[4]), partes[5], consumo)
            {
                DataRegisto = new DateTime(ticks)
            };
        }
    }

    // Classe abstrata Ponto de Agua
    public abstract class PontoDeAgua
    {
        public string Id { get; protected set; }
        public string Nome { get; protected set; }
        public string Localizacao { get; protected set; }
        public double CapacidadeLitros { get; protected set; }
        public double NivelAtualLitros { get; set; }
        public DateTime DataCriacao { get; protected set; }
        public string TipoTratamento { get; set; }
        public DateTime UltimaVerificacaoQualidade { get; set; } // NOVO FASE 2

        public PontoDeAgua(string id, string nome, string localizacao, double capacidade, string tratamento)
        {
            Id = id;
            Nome = nome;
            Localizacao = localizacao;
            CapacidadeLitros = capacidade;
            NivelAtualLitros = capacidade;
            DataCriacao = DateTime.Now;
            TipoTratamento = tratamento;
            UltimaVerificacaoQualidade = DateTime.Now; // Padrao: Agora
        }

        public abstract string GetTipo();
        public abstract double GetTaxaRecuperacao();

        public virtual bool RetirarAgua(double quantidade)
        {
            if (quantidade <= 0)
                throw new ArgumentException("Quantidade deve ser positiva.");

            if (NivelAtualLitros >= quantidade)
            {
                NivelAtualLitros -= quantidade;
                return true;
            }
            return false;
        }

        public virtual void Abastecer()
        {
            NivelAtualLitros = CapacidadeLitros;
        }

        public double CalcularDisponibilidade()
        {
            if (CapacidadeLitros == 0) return 0;
            return (NivelAtualLitros / CapacidadeLitros) * 100;
        }

        public virtual string ToFileString()
        {
            // Base: Tipo|Id|Nome|Loc|Cap|Nivel|DataTicks
            // (Derived classes will append Treatment + QualityDate)
            return string.Format("{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                GetTipo(), Id, Nome, Localizacao,
                CapacidadeLitros.ToString(CultureInfo.InvariantCulture),
                NivelAtualLitros.ToString(CultureInfo.InvariantCulture),
                DataCriacao.Ticks);
        }
    }

    // Classe Poco - herda de PontoDeAgua
    public class Poco : PontoDeAgua
    {
        public double Profundidade { get; private set; }

        public Poco(string id, string nome, string localizacao, double capacidade, double profundidade, string tratamento)
            : base(id, nome, localizacao, capacidade, tratamento)
        {
            Profundidade = profundidade;
        }

        public override string GetTipo() { return "Poco"; }
        public override double GetTaxaRecuperacao() { return 50.0; }

        public override string ToFileString()
        {
            // ...|Profundidade|Tratamento|UltimaQualidade
            return base.ToFileString() + "|" + 
                Profundidade.ToString(CultureInfo.InvariantCulture) + "|" + 
                TipoTratamento + "|" + 
                UltimaVerificacaoQualidade.Ticks;
        }
    }

    // Classe Chafariz - herda de PontoDeAgua
    public class Chafariz : PontoDeAgua
    {
        public int NumeroBicas { get; private set; }

        public Chafariz(string id, string nome, string localizacao, double capacidade, int numeroBicas, string tratamento)
            : base(id, nome, localizacao, capacidade, tratamento)
        {
            NumeroBicas = numeroBicas;
        }

        public override string GetTipo() { return "Chafariz"; }
        public override double GetTaxaRecuperacao() { return 200.0; }

        public override string ToFileString()
        {
            return base.ToFileString() + "|" + 
                NumeroBicas.ToString() + "|" + 
                TipoTratamento + "|" + 
                UltimaVerificacaoQualidade.Ticks;
        }
    }

    // Classe Tanque - herda de PontoDeAgua
    public class Tanque : PontoDeAgua
    {
        public string Material { get; private set; }

        public Tanque(string id, string nome, string localizacao, double capacidade, string material, string tratamento)
            : base(id, nome, localizacao, capacidade, tratamento)
        {
            Material = material;
        }

        public override string GetTipo() { return "Tanque"; }
        public override double GetTaxaRecuperacao() { return 0.0; }

        public override string ToFileString()
        {
            return base.ToFileString() + "|" + 
                Material + "|" + 
                TipoTratamento + "|" + 
                UltimaVerificacaoQualidade.Ticks;
        }
    }

    // Classe Consumo de Agua
    public class ConsumoAgua
    {
        public string FamiliaId { get; private set; }
        public string PontoAguaId { get; private set; }
        public double QuantidadeLitros { get; private set; }
        public DateTime DataHora { get; private set; }
        public string Observacao { get; private set; }

        public ConsumoAgua(string familiaId, string pontoAguaId, double quantidade, string observacao = "")
        {
            if (quantidade <= 0)
                throw new ArgumentException("Quantidade deve ser maior que zero.");

            FamiliaId = familiaId;
            PontoAguaId = pontoAguaId;
            QuantidadeLitros = quantidade;
            DataHora = DateTime.Now;
            Observacao = observacao;
        }

        public string ToFileString()
        {
            return string.Format("{0}|{1}|{2}|{3}|{4}",
                FamiliaId, PontoAguaId,
                QuantidadeLitros.ToString(CultureInfo.InvariantCulture),
                DataHora.ToString("dd/MM/yyyy HH:mm:ss"),
                Observacao);
        }

        public static ConsumoAgua FromFileString(string linha)
        {
            var partes = linha.Split('|');
            return new ConsumoAgua(partes[0], partes[1],
                double.Parse(partes[2], CultureInfo.InvariantCulture),
                partes.Length > 4 ? partes[4] : "");
        }
    }

    #endregion

    #region Sistema de Gestao

    public class SistemaGestaoAgua
    {
        private List<Familia> familias;
        private List<PontoDeAgua> pontosAgua;
        private List<ConsumoAgua> consumos;

        private const string ARQUIVO_FAMILIAS = "familias.txt";
        private const string ARQUIVO_PONTOS = "pontos_agua.txt";
        private const string ARQUIVO_CONSUMOS = "consumo.txt";

        public SistemaGestaoAgua()
        {
            familias = new List<Familia>();
            pontosAgua = new List<PontoDeAgua>();
            consumos = new List<ConsumoAgua>();
            CarregarDados();
        }

        #region Persistencia de Dados

        private void CarregarDados()
        {
            try
            {
                // Carregar familias
                if (File.Exists(ARQUIVO_FAMILIAS))
                {
                    var linhas = File.ReadAllLines(ARQUIVO_FAMILIAS);
                    foreach (var linha in linhas)
                    {
                        if (!string.IsNullOrWhiteSpace(linha))
                            familias.Add(Familia.FromFileString(linha));
                    }
                }

                // Carregar pontos de agua
                if (File.Exists(ARQUIVO_PONTOS))
                {
                    var linhas = File.ReadAllLines(ARQUIVO_PONTOS);
                    foreach (var linha in linhas)
                    {
                        if (!string.IsNullOrWhiteSpace(linha))
                        {
                            var partes = linha.Split('|');
                            PontoDeAgua ponto = null;
                            string tratamento = "Sem tratamento"; 
                            long ticksQualidade = DateTime.Now.Ticks;

                            // Compatibilidade: Tratamento at idx 8
                            if (partes.Length > 8) tratamento = partes[8];
                            
                            // Compatibilidade: Qualidade at idx 9
                            if (partes.Length > 9) ticksQualidade = long.Parse(partes[9]);
                            
                            switch (partes[0])
                            {
                                case "Poco":
                                    ponto = new Poco(partes[1], partes[2], partes[3],
                                        double.Parse(partes[4], CultureInfo.InvariantCulture),
                                        double.Parse(partes[7], CultureInfo.InvariantCulture),
                                        tratamento);
                                    break;
                                case "Chafariz":
                                    ponto = new Chafariz(partes[1], partes[2], partes[3],
                                        double.Parse(partes[4], CultureInfo.InvariantCulture),
                                        int.Parse(partes[7]),
                                        tratamento);
                                    break;
                                case "Tanque":
                                    ponto = new Tanque(partes[1], partes[2], partes[3],
                                        double.Parse(partes[4], CultureInfo.InvariantCulture),
                                        partes[7],
                                        tratamento);
                                    break;
                            }

                            if (ponto != null)
                            {
                                ponto.NivelAtualLitros = double.Parse(partes[5], CultureInfo.InvariantCulture);
                                ponto.UltimaVerificacaoQualidade = new DateTime(ticksQualidade);
                                pontosAgua.Add(ponto);
                            }
                        }
                    }
                }

                // Carregar consumos
                if (File.Exists(ARQUIVO_CONSUMOS))
                {
                    var linhas = File.ReadAllLines(ARQUIVO_CONSUMOS);
                    foreach (var linha in linhas)
                    {
                        if (!string.IsNullOrWhiteSpace(linha))
                            consumos.Add(ConsumoAgua.FromFileString(linha));
                    }
                }
            }
            catch (Exception ex)
            {
                UI.MostrarErro("Erro ao carregar dados: " + ex.Message);
            }
        }

        public void SalvarDados()
        {
            try
            {
                var linhasFamilias = familias.Select(f => f.ToFileString()).ToList();
                File.WriteAllLines(ARQUIVO_FAMILIAS, linhasFamilias);

                var linhasPontos = pontosAgua.Select(p => p.ToFileString()).ToList();
                File.WriteAllLines(ARQUIVO_PONTOS, linhasPontos);

                var linhasConsumos = consumos.Select(c => c.ToFileString()).ToList();
                File.WriteAllLines(ARQUIVO_CONSUMOS, linhasConsumos);
            }
            catch (Exception ex)
            {
                UI.MostrarErro("Erro ao salvar dados: " + ex.Message);
            }
        }
        
        // NOVO FASE 3
        public void FazerBackup()
        {
            UI.MostrarTitulo("BACKUP DE DADOS");
            try
            {
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                string pastaBackup = Path.Combine("Backups", timestamp);
                
                if (!Directory.Exists(pastaBackup))
                    Directory.CreateDirectory(pastaBackup);
                
                string[] arquivos = { ARQUIVO_FAMILIAS, ARQUIVO_PONTOS, ARQUIVO_CONSUMOS };
                
                foreach(var arq in arquivos)
                {
                    if (File.Exists(arq))
                    {
                        string destino = Path.Combine(pastaBackup, arq);
                        File.Copy(arq, destino);
                    }
                }
                
                UI.MostrarSucesso("Backup realizado com sucesso!");
                Console.WriteLine("Local: " + Path.GetFullPath(pastaBackup));
            }
            catch(Exception ex)
            {
                UI.MostrarErro("Erro no backup: " + ex.Message);
            }
        }

        #endregion

        #region Operacoes Principais

        public void RegistarFamilia()
        {
            UI.MostrarTitulo("REGISTAR NOVA FAMILIA");
            Console.WriteLine("(Digite 0 em qualquer campo para cancelar)");
            Console.WriteLine();

            try
            {
                string nome = UI.LerEntrada("Nome do Responsavel");
                string bi = UI.LerEntrada("BI do Responsavel");

                if (familias.Any(f => f.Responsavel.BI == bi))
                {
                    UI.MostrarErro("Ja existe uma familia registada com este BI!");
                    return;
                }

                string telefone = UI.LerEntrada("Telefone");
                int membros = int.Parse(UI.LerEntrada("Numero de Membros"));
                string endereco = UI.LerEntrada("Endereco/Bairro");
                double consumoMedio = double.Parse(UI.LerEntrada("Consumo Medio Diario (litros)"), CultureInfo.InvariantCulture);

                string id = "FAM" + (familias.Count + 1).ToString("D4");
                var pessoa = new Pessoa(nome, bi, telefone);
                var familia = new Familia(id, pessoa, membros, endereco, consumoMedio);

                familias.Add(familia);
                SalvarDados();

                UI.MostrarSucesso("\nFamilia registada com sucesso! ID: " + id);
            }
            catch (OperacaoCanceladaException)
            {
                UI.MostrarAviso("\nOperacao cancelada pelo usuario.");
            }
            catch (Exception ex)
            {
                UI.MostrarErro("\nErro ao registar familia: " + ex.Message);
            }
        }

        public void RegistarPontoAgua()
        {
            UI.MostrarTitulo("REGISTAR NOVO PONTO DE AGUA");
            Console.WriteLine("(Digite 0 em qualquer campo para cancelar)");
            Console.WriteLine();

            try
            {
                Console.WriteLine("Tipo de Ponto:");
                Console.WriteLine("1 - Poco");
                Console.WriteLine("2 - Chafariz");
                Console.WriteLine("3 - Tanque");
                
                string tipoStr = UI.LerEntrada("\nEscolha (1-3)");
                int tipo = int.Parse(tipoStr);

                string nome = UI.LerEntrada("Nome do Ponto");
                string localizacao = UI.LerEntrada("Localizacao");
                double capacidade = double.Parse(UI.LerEntrada("Capacidade (litros)"), CultureInfo.InvariantCulture);
                string tratamento = UI.LerEntrada("Tipo de Tratamento (ex: Cloracao)");

                string id = "PA" + (pontosAgua.Count + 1).ToString("D4");
                PontoDeAgua ponto = null;

                switch (tipo)
                {
                    case 1:
                        double profundidade = double.Parse(UI.LerEntrada("Profundidade (metros)"), CultureInfo.InvariantCulture);
                        ponto = new Poco(id, nome, localizacao, capacidade, profundidade, tratamento);
                        break;
                    case 2:
                        int bicas = int.Parse(UI.LerEntrada("Numero de Bicas"));
                        ponto = new Chafariz(id, nome, localizacao, capacidade, bicas, tratamento);
                        break;
                    case 3:
                        string material = UI.LerEntrada("Material");
                        ponto = new Tanque(id, nome, localizacao, capacidade, material, tratamento);
                        break;
                    default:
                        UI.MostrarErro("Tipo invalido!");
                        return;
                }

                pontosAgua.Add(ponto);
                SalvarDados();

                UI.MostrarSucesso("\nPonto de agua registado com sucesso! ID: " + id);
            }
            catch (OperacaoCanceladaException)
            {
                UI.MostrarAviso("\nOperacao cancelada pelo usuario.");
            }
            catch (Exception ex)
            {
                UI.MostrarErro("\nErro ao registar ponto de agua: " + ex.Message);
            }
        }

        public void RegistarConsumo()
        {
            UI.MostrarTitulo("REGISTAR CONSUMO DE AGUA");
            Console.WriteLine("(Digite 0 em qualquer campo para cancelar)");
            Console.WriteLine();

            try
            {
                if (familias.Count == 0 || pontosAgua.Count == 0)
                {
                    UI.MostrarAviso("E necessario ter familias e pontos de agua registados!");
                    return;
                }

                string familiaId = UI.LerEntrada("ID da Familia").ToUpper();
                var familia = familias.FirstOrDefault(f => f.Id == familiaId);
                if (familia == null) { UI.MostrarErro("Familia nao encontrada!"); return; }

                string pontoId = UI.LerEntrada("ID do Ponto de Agua").ToUpper();
                var ponto = pontosAgua.FirstOrDefault(p => p.Id == pontoId);
                if (ponto == null) { UI.MostrarErro("Ponto nao encontrado!"); return; }

                double quantidade = double.Parse(UI.LerEntrada("Quantidade (litros)"), CultureInfo.InvariantCulture);
                
                Console.Write("Observacao (opcional): ");
                string obs = Console.ReadLine();
                if (obs == "0") throw new OperacaoCanceladaException();

                if (!ponto.RetirarAgua(quantidade))
                {
                    UI.MostrarErro(string.Format("Agua insuficiente! Disponivel: {0:F2} L", ponto.NivelAtualLitros));
                    return;
                }

                consumos.Add(new ConsumoAgua(familiaId, pontoId, quantidade, obs));
                SalvarDados();

                UI.MostrarSucesso("\nConsumo registado!");
                Console.WriteLine("Restante: {0:F2} L ({1:F1}%)", ponto.NivelAtualLitros, ponto.CalcularDisponibilidade());
            }
            catch (OperacaoCanceladaException)
            {
                UI.MostrarAviso("\nOperacao cancelada.");
            }
            catch (Exception ex)
            {
                UI.MostrarErro("Erro: " + ex.Message);
            }
        }

        public void RegistarManutencao()
        {
            UI.MostrarTitulo("REGISTAR CONTROLE DE QUALIDADE / MANUTENCAO");
            try
            {
                if (pontosAgua.Count == 0) { UI.MostrarAviso("Nenhum ponto."); return; }
                
                string pontoId = UI.LerEntrada("ID do Ponto de Agua").ToUpper();
                var ponto = pontosAgua.FirstOrDefault(p => p.Id == pontoId);
                if (ponto == null) { UI.MostrarErro("Ponto nao encontrado!"); return; }

                Console.WriteLine("\nPonto: {0} ({1})", ponto.Nome, ponto.Localizacao);
                Console.WriteLine("Ultima Verificacao: {0}", ponto.UltimaVerificacaoQualidade.ToString("dd/MM/yyyy"));
                
                Console.Write("\nConfirmar nova verificacao de qualidade e manutencao? (S/N): ");
                string resp = Console.ReadLine().ToUpper();

                if (resp == "S")
                {
                    ponto.UltimaVerificacaoQualidade = DateTime.Now;
                    SalvarDados();
                    UI.MostrarSucesso("Manutencao registada e data atualizada!");
                }
            }
            catch (OperacaoCanceladaException) { }
            catch (Exception ex) { UI.MostrarErro("Erro: " + ex.Message); }
        }

        #endregion

        #region Relatorios e Listagens

        public void ListarFamilias()
        {
            UI.MostrarTitulo("FAMILIAS REGISTADAS");

            if (familias.Count == 0)
            {
                UI.MostrarAviso("Nenhuma familia registada.");
                return;
            }

            Console.WriteLine("{0,-8} {1,-25} {2,-8} {3,-12} {4,-15}", "ID", "Responsavel", "Membros", "Cons.Est.", "Endereco");
            UI.MostrarLinha();

            foreach (var f in familias)
            {
                Console.WriteLine("{0,-8} {1,-25} {2,-8} {3,-12} {4,-15}",
                    f.Id, f.Responsavel.Nome, f.NumeroMembros, f.ConsumoMedioDiario.ToString("F1"), f.Endereco);
            }

            Console.WriteLine("\nTotal: {0} familia(s)", familias.Count);
        }

        // NOVO FASE 3
        public void BuscarFamilia()
        {
            UI.MostrarTitulo("BUSCAR FAMILIA");
            try {
                string termo = UI.LerEntrada("Digite Nome ou BI").ToLower();
                var resultados = familias.Where(f => 
                    f.Responsavel.Nome.ToLower().Contains(termo) || 
                    f.Responsavel.BI.ToLower().Contains(termo)).ToList();

                if (resultados.Count == 0)
                {
                    UI.MostrarAviso("Nenhuma familia encontrada.");
                    return;
                }

                Console.WriteLine("\nEncontrados {0} resultado(s):", resultados.Count);
                UI.MostrarLinha();
                foreach (var f in resultados)
                {
                    Console.WriteLine("{0} | {1} | {2}", f.Id, f.Responsavel.Nome, f.Responsavel.BI);
                }
                UI.MostrarLinha();
            }
            catch (OperacaoCanceladaException) { }
        }

        public void ListarPontosAgua()
        {
            UI.MostrarTitulo("PONTOS DE AGUA REGISTADOS");

            if (pontosAgua.Count == 0)
            {
                UI.MostrarAviso("Nenhum ponto de agua registado.");
                return;
            }

            Console.WriteLine("{0,-8} {1,-10} {2,-15} {3,-12} {4,-11} {5}",
                "ID", "Tipo", "Nome", "Tratamento", "Ult.Verif.", "Status");
            UI.MostrarLinha();

            foreach (var p in pontosAgua)
            {
                double percentual = p.CalcularDisponibilidade();
                string status = percentual > 50 ? "OK" : percentual > 20 ? "Baixo" : "Critico";
                ConsoleColor cor = percentual > 50 ? ConsoleColor.Green : percentual > 20 ? ConsoleColor.Yellow : ConsoleColor.Red;

                string dataVerif = p.UltimaVerificacaoQualidade.ToString("dd/MM/yy");
                
                Console.Write("{0,-8} {1,-10} {2,-15} {3,-12} {4,-11} ",
                    p.Id, p.GetTipo(), 
                    p.Nome.Length > 14 ? p.Nome.Substring(0,11)+"..." : p.Nome,
                    p.TipoTratamento.Length > 11 ? p.TipoTratamento.Substring(0,8)+"..." : p.TipoTratamento,
                    dataVerif);
                
                Console.ForegroundColor = cor;
                Console.WriteLine("{0} ({1:F0}%)", status, percentual);
                Console.ResetColor();
            }
        }

        public void ConsultarConsumoPorFamilia()
        {
            UI.MostrarTitulo("CONSULTAR CONSUMO POR FAMILIA");
            try {
                if (familias.Count == 0) { UI.MostrarAviso("Sem familias."); return; }
                string fid = UI.LerEntrada("ID da Familia").ToUpper();
                var fam = familias.FirstOrDefault(f => f.Id == fid);
                if (fam == null) { UI.MostrarErro("Nao encontrada."); return; }

                var lista = consumos.Where(c => c.FamiliaId == fid).ToList();
                Console.WriteLine("\nFamilia: " + fam.Responsavel.Nome);
                UI.MostrarLinha();
                foreach(var c in lista)
                {
                    var p = pontosAgua.FirstOrDefault(x => x.Id == c.PontoAguaId);
                    Console.WriteLine("{0} - {1}: {2}L", c.DataHora, p != null ? p.Nome : "?", c.QuantidadeLitros);
                }
            } catch (OperacaoCanceladaException) { }
        }

        public void MenuRelatorios()
        {
            UI.MostrarTitulo("RELATORIOS E ESTATISTICAS");
            Console.WriteLine(" 1 - Estatisticas de Consumo");
            Console.WriteLine(" 2 - Impacto Social");
            Console.WriteLine(" 3 - Status dos Pontos");
            Console.WriteLine(" 0 - Voltar");
            
            try {
                string op = UI.LerEntrada("Opcao");
                switch(op)
                {
                    case "1": RelatorioEstatisticas(); break;
                    case "2": RelatorioImpactoSocial(); break;
                    case "3": ListarPontosAgua(); break;
                }
            } catch (Exception) { }
        }

        private void RelatorioEstatisticas()
        {
            UI.MostrarTitulo("ESTATISTICAS DE CONSUMO");
            
            // Logica simplificada para exibicao
            var relatorio = new System.Text.StringBuilder();
            relatorio.AppendLine("RELATORIO ESTATISTICO\nData: " + DateTime.Now);
            relatorio.AppendLine(new string('-', 40));

            Console.WriteLine("TOP 3 FAMILIAS QUE MAIS CONSOMEM:");
            relatorio.AppendLine("TOP 3 FAMILIAS:");
            
            var topFamilias = consumos.GroupBy(c => c.FamiliaId)
                                      .Select(g => new { Id = g.Key, Total = g.Sum(c => c.QuantidadeLitros) })
                                      .OrderByDescending(x => x.Total)
                                      .Take(3);
            
            foreach(var item in topFamilias)
            {
                var fam = familias.FirstOrDefault(f => f.Id == item.Id);
                string linha = string.Format(" - {0}: {1:F2} Litros", fam != null ? fam.Responsavel.Nome : item.Id, item.Total);
                Console.WriteLine(linha);
                relatorio.AppendLine(linha);
            }
            Console.WriteLine();
            relatorio.AppendLine();

            Console.WriteLine("PONTOS DE AGUA MAIS UTILIZADOS:");
            relatorio.AppendLine("PONTOS TOP 3:");
            var topPontos = consumos.GroupBy(c => c.PontoAguaId)
                                    .Select(g => new { Id = g.Key, Count = g.Count(), Vol = g.Sum(c => c.QuantidadeLitros) })
                                    .OrderByDescending(x => x.Vol)
                                    .Take(3);

            foreach(var item in topPontos)
            {
                var p = pontosAgua.FirstOrDefault(pt => pt.Id == item.Id);
                string linha = string.Format(" - {0}: {1} retiradas ({2:F2} L)", p != null ? p.Nome : item.Id, item.Count, item.Vol);
                Console.WriteLine(linha);
                relatorio.AppendLine(linha);
            }

            VerificarExportacao(relatorio.ToString());
        }

        private void RelatorioImpactoSocial()
        {
            UI.MostrarTitulo("RELATORIO DE IMPACTO SOCIAL");
            
            int totalPessoas = familias.Sum(f => f.NumeroMembros);
            double totalAgua = consumos.Sum(c => c.QuantidadeLitros);
            
            Console.WriteLine(" PESSOAS BENEFICIADAS: {0}", totalPessoas);
            Console.WriteLine(" FAMILIAS ATENDIDAS:   {0}", familias.Count);
            Console.WriteLine(" TOTAL DISTRIBUIDO:    {0:N2} Litros", totalAgua);
            
            if (totalPessoas > 0)
                Console.WriteLine(" MEDIA PER CAPITA:     {0:F2} Litros/pessoa", totalAgua / totalPessoas);
                
            Console.WriteLine("\n Este sistema esta garantindo o acesso a agua potavel");
            Console.WriteLine(" para a nossa comunidade, melhorando a saude e qualidade de vida!");
            
            string conteudo = string.Format("IMPACTO SOCIAL\nBeneficiarios: {0}\nFamilias: {1}\nTotal Agua: {2:F2}",
                totalPessoas, familias.Count, totalAgua);
            VerificarExportacao(conteudo);
        }
        
        // NOVO FASE 3
        private void VerificarExportacao(string conteudo)
        {
            Console.WriteLine("\n[E] Exportar Relatorio  [ENTER] Voltar");
            string opcao = Console.ReadLine().ToUpper();
            if (opcao == "E")
            {
                try {
                    if (!Directory.Exists("Relatorios")) Directory.CreateDirectory("Relatorios");
                    string filename = Path.Combine("Relatorios", "Relatorio_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt");
                    File.WriteAllText(filename, conteudo);
                    UI.MostrarSucesso("Salvo em: " + filename);
                    Console.ReadKey();
                } catch (Exception ex) {
                    UI.MostrarErro("Erro ao exportar: " + ex.Message);
                }
            }
        }

        public void AbastecerPonto()
        {
            UI.MostrarTitulo("ABASTECER");
            try {
                string pid = UI.LerEntrada("ID Ponto").ToUpper();
                var p = pontosAgua.FirstOrDefault(x => x.Id == pid);
                if (p!=null) {
                     p.Abastecer();
                     SalvarDados();
                     UI.MostrarSucesso("Abastecido!");
                }
            } catch (Exception) {}
        }

        #endregion

        #region Dashboard

        public void MostrarDashboard()
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("===================================================================");
            Console.WriteLine("   PAINEL DE CONTROLE - GESTAO DE AGUA (Fase 3)");
            Console.WriteLine("===================================================================");
            Console.ResetColor();

            // Stats
            double totalCapacidade = pontosAgua.Sum(p => p.CapacidadeLitros);
            double totalAgua = pontosAgua.Sum(p => p.NivelAtualLitros);
            double consumoDiarioEstimado = familias.Sum(f => f.ConsumoMedioDiario);
            int diasRestantes = consumoDiarioEstimado > 0 ? (int)(totalAgua / consumoDiarioEstimado) : 999;

            Console.WriteLine("\n [RESUMO DO SISTEMA]");
            Console.WriteLine(" Familias: {0,-5} | Pontos: {1,-5} | Beneficiarios: {2}", 
                familias.Count, pontosAgua.Count, familias.Sum(f=>f.NumeroMembros));
            
            Console.Write(" Agua Disp.: ");
            if (totalAgua < totalCapacidade * 0.2) Console.ForegroundColor = ConsoleColor.Red;
            else if (totalAgua < totalCapacidade * 0.5) Console.ForegroundColor = ConsoleColor.Yellow;
            else Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("{0:N0} L ({1:F1}%)", totalAgua, totalCapacidade > 0 ? (totalAgua/totalCapacidade)*100 : 0);
            Console.ResetColor();

            Console.WriteLine(" Autonomia:  {0} dias (Estimado)", diasRestantes > 365 ? ">1 Ano" : diasRestantes + " dias");

            // Alertas
            Console.WriteLine("\n [ALERTAS]");
            bool temAlerta = false;

            // Alerta Nivel
            var criticos = pontosAgua.Where(p => p.CalcularDisponibilidade() < 20).ToList();
            if (criticos.Any())
            {
                Console.ForegroundColor = ConsoleColor.Red;
                foreach(var p in criticos) Console.WriteLine(" [!] NIVEL CRITICO: {0} ({1:F0}%)", p.Nome, p.CalcularDisponibilidade());
                Console.ResetColor();
                temAlerta = true;
            }

            // Alerta Qualidade (> 30 dias)
            var vencidos = pontosAgua.Where(p => (DateTime.Now - p.UltimaVerificacaoQualidade).TotalDays > 30).ToList();
            if (vencidos.Any())
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                foreach (var p in vencidos) Console.WriteLine(" [!] VERIFICAR QUALIDADE: {0} (Ultima: {1})", p.Nome, p.UltimaVerificacaoQualidade.ToString("dd/MM"));
                Console.ResetColor();
                temAlerta = true;
            }

            if (!temAlerta)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine(" Nenhum alerta pendente. Sistema Saudavel!");
                Console.ResetColor();
            }

            Console.WriteLine("\n-------------------------------------------------------------------");
        }

        #endregion

        public void Executar()
        {
            while (true)
            {
                MostrarDashboard();
                UI.MostrarMenuOpcoes();
                
                string input = Console.ReadLine();
                if (input == "0") break;

                switch (input)
                {
                    case "1": RegistarFamilia(); break;
                    case "2": ListarFamilias(); break;
                    case "3": RegistarPontoAgua(); break;
                    case "4": RegistarManutencao(); break;
                    case "5": RegistarConsumo(); break;
                    case "6": ConsultarConsumoPorFamilia(); break;
                    case "7": MenuRelatorios(); break;
                    case "8": AbastecerPonto(); break;
                    case "9": FazerBackup(); break; // Opcao 9: Backup
                    case "10": BuscarFamilia(); break; // Opcao 10: Buscar
                    default: UI.MostrarErro("Opcao invalida!"); break;
                }
                
                Console.WriteLine("\nPressione qualquer tecla...");
                Console.ReadKey();
            }
            
            SalvarDados();
            UI.MostrarEncerramento();
        }
    }

    #endregion

    #region Interface do Usuario (UI)

    public static class UI
    {
        public static string LerEntrada(string mensagem, bool permitirCancelar = true)
        {
            Console.Write(mensagem + ": ");
            string entrada = Console.ReadLine();
            
            if (permitirCancelar && (entrada == "0" || string.IsNullOrWhiteSpace(entrada)))
            {
                throw new OperacaoCanceladaException();
            }
            
            return entrada;
        }

        public static void MostrarMenuOpcoes()
        {
            Console.WriteLine("\n MENU PRINCIPAL:");
            Console.WriteLine(" 1. Registar Familia       5. Registar Consumo      9. Fazer Backup");
            Console.WriteLine(" 2. Listar Familias        6. Historico Familia    10. Buscar Familia");
            Console.WriteLine(" 3. Novo Ponto Agua        7. Relatorios & Stats");
            Console.WriteLine(" 4. Registar Manutencao    8. Abastecer Ponto");
            Console.WriteLine(" 0. Sair e Salvar");
            Console.Write("\n Escolha: ");
        }

        public static void MostrarTitulo(string titulo)
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("=== " + titulo + " ===");
            Console.ResetColor();
            Console.WriteLine();
        }

        public static void MostrarLinha()
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine(new string('-', 60));
            Console.ResetColor();
        }

        public static void MostrarSucesso(string mensagem)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("OK: " + mensagem);
            Console.ResetColor();
        }

        public static void MostrarErro(string mensagem)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("ERRO: " + mensagem);
            Console.ResetColor();
        }

        public static void MostrarAviso(string mensagem)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("INFO: " + mensagem);
            Console.ResetColor();
        }

        public static void MostrarEncerramento()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("\nSistema encerrado com sucesso.");
            Console.ResetColor();
        }
    }

    #endregion

    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            var app = new SistemaGestaoAgua();
            app.Executar();
        }
    }
}