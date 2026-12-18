using Dziennik_szkolny.Domain.Komunikaty;
using Dziennik_szkolny.Infrastructure.Identyfikatory;
using Dziennik_szkolny.ViewModel.Uzytkownik;

namespace Dziennik_szkolny.Tests.Infrastructure.Serwisy.Uzytkownik
{
    public class ZmianaWlasnegoHaslaChicago : BazaTestowaUzytkownikow
    {
        private const string NieprawidloweHaslo = "nieprawidlowe_haslo";

        [Fact]
        public async Task ZmienHasloUzytkownikaAsync_NieprawidloweObecneHaslo_ZwracaFalseIKomunikat()
        {
            // Arrange
            var uzytkownik = await PrzygotujUzytkownikaAsync();

            // Act
            var wynikEdycji = await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, NieprawidloweHaslo, "NoweHaslo1!");

            // Assert
            Assert.False(wynikEdycji.Stan);
            Assert.Equal(KomunikatyIdentity.NieprawidloweObecneHaslo, wynikEdycji.Komunikat);
        }

        [Fact]
        public async Task ZmienHasloUzytkownikaAsync_SprawdzenieRosnieciaBlokady_ZwracaFalseIStanBlokady()
        {
            // Arrange
            var uzytkownik = await PrzygotujUzytkownikaAsync();
            Assert.Equal(0, uzytkownik.AccessFailedCount);

            // Act
            var wynikEdycji = await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, NieprawidloweHaslo, "NoweHaslo1!");

            // Assert
            Assert.False(wynikEdycji.Stan);
            Assert.Equal(1, uzytkownik.AccessFailedCount);
        }

        [Fact]
        public async Task ZmienHasloUzytkownikaAsync_LicznikZapisanyWBazie_ZwracaFalseIStanBlokady()
        {
            // Arrange
            var uzytkownik = await PrzygotujUzytkownikaAsync();
            Assert.Equal(0, uzytkownik.AccessFailedCount);

            // Act
            _kontekst.ChangeTracker.Clear();
            var wynikEdycji = await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, NieprawidloweHaslo, "NoweHaslo1!");

            // Assert
            Assert.False(wynikEdycji.Stan);
            var uzytkownikPoZmianie = await _userManager.FindByIdAsync(uzytkownik.Id);
            Assert.Equal(1, uzytkownikPoZmianie.AccessFailedCount);
        }

        [Fact]
        public async Task ZmienHasloUzytkownikaAsync_TestBlokady_ZwracaFalseIKomunikat()
        {
            // Arrange
            var uzytkownik = await PrzygotujUzytkownikaAsync();

            // Act
            for (int i = 0; i < 4; i++)
            {
                await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, NieprawidloweHaslo, "NoweHaslo1!");
            }
            var wynikEdycji = await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, NieprawidloweHaslo, "NoweHaslo1!");

            // Assert
            Assert.False(wynikEdycji.Stan);
            Assert.Equal(0, uzytkownik.AccessFailedCount);
            Assert.True(await _userManager.IsLockedOutAsync(uzytkownik));
            Assert.Contains(KomunikatyIdentity.ZostalesZablokowany, wynikEdycji.Komunikat);
        }

        [Fact]
        public async Task ZmienHasloUzytkownikaAsync_BlokadaKontaOdrzuceniePoprawnejZmiany_SprawdzaCzyZawieraKomunikat()
        {
            // Arrange
            var uzytkownik = await PrzygotujUzytkownikaAsync();

            // Act
            for (int i = 0; i < 5; i++)
            {
                await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, NieprawidloweHaslo, "NoweHaslo1!");
            }
            var wynikEdycji = await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, StaleHaslo, "NoweHaslo1!");

            // Assert
            Assert.Contains(KomunikatyIdentity.ZostalesZablokowany, wynikEdycji.Komunikat);
        }

        [Fact]
        public async Task ZmienHasloUzytkownikaAsync_RestartLicznikaPoZmianieHasla_ZwracaTrueIKomunikat()
        {
            // Arrange
            var uzytkownik = await PrzygotujUzytkownikaAsync();

            // Act
            await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, NieprawidloweHaslo, "NoweHaslo1!");
            Assert.Equal(1, uzytkownik.AccessFailedCount);
            var wynikEdycji = await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, StaleHaslo, "NoweHaslo1!");

            // Assert
            Assert.True(wynikEdycji.Stan);
            Assert.Equal(0, uzytkownik.AccessFailedCount);
            Assert.Equal(KomunikatyIdentity.UdanaZmianaHasla, wynikEdycji.Komunikat);
        }

        [Fact]
        public async Task ZmienHasloUzytkownikaAsync_PorownanieHaszyHaslaNieZmieniono_PorownujeTekst()
        {
            // Arrange
            var uzytkownik = await PrzygotujUzytkownikaAsync();

            var haszPrzedEdycja = uzytkownik.PasswordHash;

            // Act
            await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, NieprawidloweHaslo, "NoweHaslo1!");

            var haszPoEdycji = uzytkownik.PasswordHash;

            // Assert
            Assert.Equal(haszPrzedEdycja, haszPoEdycji);
        }

        [Fact]
        public async Task ZmienHasloUzytkownikaAsync_PorownanieHaszyHaslaZmieniono_PorownujeTekst()
        {
            // Arrange
            var uzytkownik = await PrzygotujUzytkownikaAsync();

            var haszPrzedEdycja = uzytkownik.PasswordHash;

            // Act
            await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, StaleHaslo, "NoweHaslo1!");

            var haszPoEdycji = uzytkownik.PasswordHash;

            // Assert
            Assert.NotEqual(haszPrzedEdycja, haszPoEdycji);
            Assert.True(await _userManager.CheckPasswordAsync(uzytkownik, "NoweHaslo1!"));
        }

        [Fact]
        public async Task ZmienHasloUzytkownikaAsync_PoprawnaZmiana_ZwracaTrueIKomunikat()
        {
            // Arrange
            var uzytkownik = await PrzygotujUzytkownikaAsync();

            // Act
            var wynikEdycji = await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, StaleHaslo, "NoweHaslo1!");

            // Assert
            Assert.True(wynikEdycji.Stan);
            Assert.Equal(KomunikatyIdentity.UdanaZmianaHasla, wynikEdycji.Komunikat);
        }

        [Fact]
        public async Task ZmienHasloUzytkownikaAsync_NoweIStareHaslaIdentyczne_ZwracaFalseIKomunikat()
        {
            // Arrange
            var uzytkownik = await PrzygotujUzytkownikaAsync();

            // Act
            var wynikEdycji = await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, StaleHaslo, StaleHaslo);

            // Assert
            Assert.False(wynikEdycji.Stan);
            Assert.Equal(KomunikatyIdentity.IdentyczneHasla, wynikEdycji.Komunikat);
        }

        [Theory]
        [InlineData("NoweHaslo1", KomunikatyIdentity.HasloBezZnakuSpecjalnego)]
        [InlineData("NoweHaslo!", KomunikatyIdentity.HasloBezCyfry)]
        [InlineData("nowehaslo1!", KomunikatyIdentity.HasloBezWielkiejLitery)]
        [InlineData("NOWEHASLO1!", KomunikatyIdentity.HasloBezMalejLitery)]
        [InlineData("nO1!", KomunikatyIdentity.HasloZaKrotkie)]
        public async Task ZmienHasloUzytkownikaAsync_WalidacjaHasla_ZwracaFalseIKomunikat(string noweHaslo, string oczekiwanyKomunikat)
        {
            // Arrange
            var uzytkownik = await PrzygotujUzytkownikaAsync();

            // Act
            var wynikEdycji = await _zarzadzajUzytkownikemService.ZmienHasloUzytkownikaAsync(uzytkownik.Id, StaleHaslo, noweHaslo);

            // Assert
            Assert.False(wynikEdycji.Stan);
            Assert.Equal(oczekiwanyKomunikat, wynikEdycji.Komunikat);
        }

        private async Task<LoginUzytkownika> PrzygotujUzytkownikaAsync()
        {
            var (admin, idRoli) = await PrzygotujAdminaAsync();

            var uzytkownik = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);

            var wynikDodania = await _sut.DodajUzytkownikaAsync(uzytkownik, admin);

            Assert.True(wynikDodania.CzyUdane, wynikDodania.Komunikat);

            return await _userManager.FindByNameAsync("UżytkownikA");
        }
    }
}
