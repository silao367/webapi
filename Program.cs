using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase("MeuBanco"));

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// --- SEUS NOVOS ENDPOINTS ---

// 1. Endpoint GET: Buscar itens do Banco de Dados
app.MapGet("/produtos", async (AppDbContext db) => 
    await db.Produtos.ToListAsync())
    .WithName("GetProdutos");

// 2. Endpoint POST: Validação de Hash
app.MapPost("/validar-hash", (ValidacaoRequest request) =>
{
    if (string.IsNullOrEmpty(request.Texto) || string.IsNullOrEmpty(request.HashInformado))
        return Results.BadRequest("Dados incompletos.");

    // Cálculo do Hash SHA256
    var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(request.Texto));
    var hashCalculado = Convert.ToHexString(bytes);

    var ehValido = hashCalculado.Equals(request.HashInformado, StringComparison.OrdinalIgnoreCase);

    return Results.Ok(new { 
        valido = ehValido, 
        hashGerado = hashCalculado 
    });
})
.WithName("PostValidarHash");

// 3. Endpoint POST: Salvar um novo produto no banco
app.MapPost("/produtos", async (Produto produto, AppDbContext db) =>
{
    // Adiciona o objeto ao rastreamento do Entity Framework
    db.Produtos.Add(produto);
    
    // Persiste as mudanças no banco de dados real
    await db.SaveChangesAsync();

    // Retorna o status 201 (Created) e o objeto que foi criado
    return Results.Created($"/produtos/{produto.Id}", produto);
})
.WithName("PostProduto");


app.Run();



// --- ESTRUTURAS DE APOIO (Pode ficar no fim do arquivo ou em arquivos separados) ---

public record ValidacaoRequest(string Texto, string HashInformado);

public class Produto 
{
    public int Id { get; set; } // O EF entende automaticamente que 'Id' é chave primária
    public string Nome { get; set; } = string.Empty;
    public decimal Preco { get; set; } // preço para ficar mais completo
}

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<Produto> Produtos => Set<Produto>();
}

