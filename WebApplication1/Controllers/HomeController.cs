using System.Data;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        public HomeController(AppDbContext context)
        {
            _context = context;
        }


        public IActionResult Index(string id)
        {
            var filtros = new Filtros(id);

            ViewBag.Filtros = filtros;
            ViewBag.Categorias = _context.Categorias.ToList();
            ViewBag.Trasacoes = _context.Transacoes.ToList();
            ViewBag.DataOperacao = Filtros.ValoresDataOperacao;


            IQueryable<Financeiro> consulta = _context.Financas
                .Include(x => x.transacao)
                .Include(x => x.Categoria);


            if (filtros.TemCategoria)
            {
                consulta = consulta.Where(c => c.CategoriaId == filtros.CategoriaId);

            }
            ;
            if (filtros.TemTransacao)
            {
                consulta = consulta.Where(c => c.TransacaoId == filtros.TransacaoId);
            }

            if (filtros.TemDataOperacao)
            {
                var hoje = DateTime.Today;

                if (filtros.EPassado)
                {
                    consulta = consulta.Where(c => c.DataDaOperacao < hoje);
                }
                if (filtros.EFuturo)
                {
                    consulta = consulta.Where(c => c.DataDaOperacao > hoje);
                }

                if (filtros.EHoje)
                {
                    consulta = consulta.Where(c => c.DataDaOperacao == hoje);
                }
            }
            var financas = consulta.OrderBy(d => d.DataDaOperacao).ToList();

            return View(financas);

        }

        public IActionResult RemoverTransacao(int id)
        {
            var financa = _context.Financas.Find(id);
            _context.Remove(financa);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        public IActionResult AdicionarCategoria()
        {
            var categoria = new Categoria { CategoriaId = "categoria" };
            return View(categoria);
        }

        public IActionResult SomatoriaValores()
        {
            var resultados = from g in _context.Financas
                             .Include(x => x.Categoria)
                             .Include(x => x.transacao)
                             .ToList()
                             group g by new { g.CategoriaId } into total
                             select new
                             {
                                 CategoriaNome = total.First().Categoria.Nome,
                                 TransacaoNome = total.First().transacao.Nome,
                                 DataOperacao = total.First().DataDaOperacao,
                                 Total = total.Sum(c => c.Valor)
                                 
                             };

            var ganhos = _context.Financas
                .Include(x => x.Categoria)
                .Include(x => x.transacao)
                .Where(x => x.TransacaoId == "ganho")
                .Sum(x => x.Valor);

            var gasto = _context.Financas
              .Include(x => x.Categoria)
              .Include(x => x.transacao)
              .Where(x => x.TransacaoId == "gasto")
              .Sum(x => x.Valor);

            var diferenca = ganhos - gasto;

            List<RegistroFinanceiros> registros = new List<RegistroFinanceiros>();

            foreach (var resultado in resultados)
            {
                var registro = new RegistroFinanceiros()
                {
                    CategoriaNome = resultado.CategoriaNome,
                    TransacaoNome = resultado.TransacaoNome,
                    DataOperacao = resultado.DataOperacao.ToString("dd/MM/yyyy"),
                    ValorCategoria = resultado.Total.ToString("F"),
                    Ganhos = ganhos.ToString("F"),
                    Gastos = gasto.ToString("F"),
                    Diferenca = diferenca.ToString("F"),
                };
                registros.Add(registro);
        
            }
            return View(registros);
        }

        [HttpPost]
        public IActionResult Filtrar(string[] filtro)
        {
            string id = string.Join("-", filtro);
            return RedirectToAction("Index", new { ID = id });
        }
        [HttpPost]
        public IActionResult AdicionarCategoria(Categoria categoria)
        {
            if (ModelState.IsValid)
            {
                var categoriaBanco = new Categoria
                {
                    CategoriaId = categoria.Nome.ToLower(),
                    Nome = categoria.Nome,
                };
                _context.Categorias.Add(categoriaBanco);
                _context.SaveChanges();

                return RedirectToAction("Index");
            }
            else
            {
                return View(categoria);
            }
        }
        public IActionResult Adicionartransacao(Financeiro financeiro)
        {
            if (ModelState.IsValid)
            {
                _context.Financas.Add(financeiro);
                _context.SaveChanges();

                return RedirectToAction("Index");
            }
            else
            {
                ViewBag.Categorias = _context.Categorias.ToList();
                ViewBag.Transacoes = _context.Transacoes.ToList();

                return View(financeiro);
            }

        }
    }
}
