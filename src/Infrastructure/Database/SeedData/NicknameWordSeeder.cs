using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Database.SeedData
{
    // Inserts a starter list of nickname words when the table is empty. The kiosk needs at least 10 active words
    // and DeleteWordUseCase won't go below 10.
    public sealed class NicknameWordSeeder(OkolarietDbContext db, ILogger<NicknameWordSeeder> logger)
    {
        private static readonly string[] Words =
        [
            "Modig", "Glad", "Sej", "Klog", "Hurtig", "Stærk", "Venlig", "Snu", "Rolig", "Frisk",
            "Kvik", "Sjov", "Flink", "Vild", "Munter", "Livlig", "Smart", "Kæk", "Lystig", "Nysgerrig",
            "Behændig", "Adræt", "Hjælpsom", "Ivrig", "Kreativ", "Rask", "Snild", "Tapper", "Trofast", "Vågen",
            "Varm", "Blid", "Glitrende", "Lysende", "Strålende", "Funklende", "Sprudlende", "Hoppende", "Dansende", "Syngende",
            "Smilende", "Grøn", "Blå", "Gylden", "Kosmisk", "Magisk", "Mægtig", "Super", "Lynhurtig", "Robust",
            "Odder", "Delfin", "Pingvin", "Skildpadde", "Hval", "Sæl", "Ræv", "Ugle", "Pindsvin", "Egern",
            "Krabbe", "Blæksprutte", "Søstjerne", "Gople", "Hummer", "Rokke", "Haj", "Laks", "Torsk", "Makrel",
            "Hvalros", "Isbjørn", "Lunde", "Måge", "Pelikan", "Flamingo", "Ørn", "Falk", "Svane", "And",
            "Frø", "Salamander", "Bæver", "Elg", "Hjort", "Grævling", "Mår", "Bi", "Humlebi", "Sommerfugl",
            "Mariehøne", "Guldsmed", "Snegl", "Myre", "Musling", "Søhest", "Koral", "Narhval", "Sardin", "Rødspætte"
        ];

        public async Task SeedAsync(CancellationToken ct = default)
        {
            // If any word exists, staff may have edited the list, so never add to or overwrite it.
            if (await db.NicknameWords.AnyAsync(ct))
                return;

            db.NicknameWords.AddRange(Words.Select(w => NicknameWord.Create(w)));
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Seeded {Count} nickname words.", Words.Length);
        }
    }
}