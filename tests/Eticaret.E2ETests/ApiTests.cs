using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Eticaret.E2ETests;

public class ApiTests : TestBase
{
    [Test]
    public async Task FilterProducts_SortsByPriceAscending()
    {
        var prices = (await Filter("SortBy=FiyatArtan")).Select(Price).ToList();
        Assert.That(prices, Is.Not.Empty, "Veritabanında ürün olmalı.");
        Assert.That(prices, Is.Ordered.Ascending);
    }

    [Test]
    public async Task FilterProducts_SortsByPriceDescending()
    {
        var prices = (await Filter("SortBy=FiyatAzalan")).Select(Price).ToList();
        Assert.That(prices, Is.Not.Empty);
        Assert.That(prices, Is.Ordered.Descending);
    }

    [Test]
    public async Task FilterProducts_RespectsPriceRange()
    {
        var all = await Filter("");
        Assert.That(all, Is.Not.Empty);
        var price = Price(all[0]);

        var result = await Filter($"MinPrice={price}&MaxPrice={price}");

        Assert.That(result, Is.Not.Empty);
        Assert.That(result.Select(Price), Is.All.EqualTo(price));
    }

    [Test]
    public async Task GetProductJson_ReturnsRequestedProduct()
    {
        var all = await Filter("");
        Assert.That(all, Is.Not.Empty);
        var id = all[0].GetProperty("Id").GetInt32();

        var response = await Context.APIRequest.GetAsync($"/Main/GetProductJson?ProductID={id}");
        var json = await response.JsonAsync();

        Assert.That(json!.Value.GetProperty("Id").GetInt32(), Is.EqualTo(id));
    }

    [Test, Category("KnownBug")]
    public async Task FilterProducts_UnknownBrand_ReturnsEmpty()
    {
        // Kod metin içinde arama yaptığı için "12345", 1-5 numaralı markalarla da eşleşiyor.
        Assert.That(await Filter("Brands=12345"), Is.Empty);
    }

    private static int Price(JsonElement product) => product.GetProperty("Price").GetInt32();

    private async Task<JsonElement[]> Filter(string query)
    {
        var response = await Context.APIRequest.GetAsync($"/Main/FilterProducts?{query}");
        Assert.That(response.Status, Is.EqualTo(200));
        var json = await response.JsonAsync();
        return json!.Value.EnumerateArray().ToArray();
    }
}
