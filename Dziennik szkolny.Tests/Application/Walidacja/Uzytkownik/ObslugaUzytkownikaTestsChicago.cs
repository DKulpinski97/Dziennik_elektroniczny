using Dziennik_szkolny.ViewModel.Uzytkownik;

namespace Dziennik_szkolny.Tests.Application.Walidacja.Uzytkownik
{
    public class ObslugaUzytkownikaTestsChicago : BazaTestowaUzytkownikow
    {

        [Fact]
        public async Task DodajUzytkownikaAsync_EmailJuzIstniejeWInnejWielkosciLiter_ZwracaKomunikatIFalse()
        {
            // Arrange
            var (admin, idRoli) = await PrzygotujAdminaAsync();
            var uzytkownik1 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);
            var wynikUzytkownik1 = await _sut.DodajUzytkownikaAsync(uzytkownik1, admin);

            Assert.True(wynikUzytkownik1.CzyUdane, wynikUzytkownik1.Komunikat);

            var uzytkownik2 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikB", "TEST@EMAIL.COM", "90051512340", idRoli);
            // Act
            var wynikUzytkownik2 = await _sut.DodajUzytkownikaAsync(uzytkownik2, admin);
            // Assert
            Assert.Equal("Użytkownik o takim emailu już istnieje.", wynikUzytkownik2.Komunikat);
            Assert.False(wynikUzytkownik2.CzyUdane);
        }
        [Fact]
        public async Task EdytujUzytkownikaAsync_BezZmianyEmaila_Przechodzi()
        {
            // Arrange
            var (admin, idRoli) = await PrzygotujAdminaAsync();

            var uzytkownik1 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);

            var wynikDodania = await _sut.DodajUzytkownikaAsync(uzytkownik1, admin);

            Assert.True(wynikDodania.CzyUdane, wynikDodania.Komunikat);

            var uzytkownik = await _userManager.FindByNameAsync("UżytkownikA");
            var uzytkownik2 = NowyModel<EdytujUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);
            uzytkownik2.IdUzytkownika = uzytkownik.Id;
            // Act
            var wynik = await _sut.EdytujUzytkownikaAsync(uzytkownik2, admin);

            // Assert
            Assert.True(wynik.CzyUdane);
            Assert.Equal("Dane użytkownika zostały zmienione.", wynik.Komunikat);
        }
        [Fact]
        public async Task EdytujUzytkownikaAsync_ZmianaWielkosciLiterWlasnegoEmaila_Przechodzi()
        {
            // Arrange
            var (admin, idRoli) = await PrzygotujAdminaAsync();

            var uzytkownik1 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);

            var wynikDodania = await _sut.DodajUzytkownikaAsync(uzytkownik1, admin);

            Assert.True(wynikDodania.CzyUdane, wynikDodania.Komunikat);
            var uzytkownik = await _userManager.FindByNameAsync("UżytkownikA");
            var uzytkownik2 = NowyModel<EdytujUzytkownikaViewModel>("UżytkownikA", "TeSt@email.com", "65061039163", idRoli);
            uzytkownik2.IdUzytkownika = uzytkownik.Id;
            // Act
            var wynik = await _sut.EdytujUzytkownikaAsync(uzytkownik2, admin);

            // Assert
            Assert.True(wynik.CzyUdane);
            Assert.Equal("Dane użytkownika zostały zmienione.", wynik.Komunikat);
        }
        [Fact]
        public async Task EdytujUzytkownikaAsync_EmailInnegoKonta_ZwracaKomunikatIFalse()
        {
            // Arrange
            var (admin, idRoli) = await PrzygotujAdminaAsync();

            var uzytkownik1 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);

            var wynikDodania1 = await _sut.DodajUzytkownikaAsync(uzytkownik1, admin);

            var uzytkownik2 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikB", "test1@email.com", "90051512340", idRoli);

            var wynikDodania2 = await _sut.DodajUzytkownikaAsync(uzytkownik2, admin);

            Assert.True(wynikDodania1.CzyUdane, wynikDodania1.Komunikat);
            Assert.True(wynikDodania2.CzyUdane, wynikDodania2.Komunikat);

            var uzytkownik = await _userManager.FindByNameAsync("UżytkownikA");
            var zmieniony = NowyModel<EdytujUzytkownikaViewModel>("UżytkownikA", "test1@email.com", "65061039163", idRoli);
            zmieniony.IdUzytkownika = uzytkownik.Id;

            // Act
            var wynik = await _sut.EdytujUzytkownikaAsync(zmieniony, admin);

            // Assert
            Assert.False(wynik.CzyUdane);
            Assert.Equal("Użytkownik o takim emailu już istnieje.", wynik.Komunikat);
        }
        [Fact]
        public async Task EdytujUzytkownikaAsync_EmailInnegoKontaZmianaWielkosciLiter_ZwracaKomunikatIFalse()
        {
            // Arrange
            var (admin, idRoli) = await PrzygotujAdminaAsync();
            var uzytkownik1 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);
            var wynikDodania1 = await _sut.DodajUzytkownikaAsync(uzytkownik1, admin);

            var uzytkownik2 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikB", "test1@email.com", "90051512340", idRoli);
            var wynikDodania2 = await _sut.DodajUzytkownikaAsync(uzytkownik2, admin);

            Assert.True(wynikDodania1.CzyUdane, wynikDodania1.Komunikat);
            Assert.True(wynikDodania2.CzyUdane, wynikDodania2.Komunikat);

            var uzytkownik = await _userManager.FindByNameAsync("UżytkownikA");
            var zmieniony = NowyModel<EdytujUzytkownikaViewModel>("UżytkownikA", "TeSt1@email.com", "65061039163", idRoli);
            zmieniony.IdUzytkownika = uzytkownik.Id;

            // Act
            var wynik = await _sut.EdytujUzytkownikaAsync(zmieniony, admin);

            // Assert
            Assert.False(wynik.CzyUdane);
            Assert.Equal("Użytkownik o takim emailu już istnieje.", wynik.Komunikat);
        }
        [Fact]
        public async Task DodajUzytkownikaAsync_LoginZajęty_ZwracaKomunikatIFalse()
        {
            // Arrange
            var (admin, idRoli) = await PrzygotujAdminaAsync();
            var uzytkownik1 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);
            var wynikUzytkownik1 = await _sut.DodajUzytkownikaAsync(uzytkownik1, admin);

            Assert.True(wynikUzytkownik1.CzyUdane, wynikUzytkownik1.Komunikat);

            var uzytkownik2 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test1@email.com", "90051512340", idRoli);
            // Act
            var wynikUzytkownik2 = await _sut.DodajUzytkownikaAsync(uzytkownik2, admin);
            // Assert
            Assert.Equal("Użytkownik o takim loginie już istnieje.", wynikUzytkownik2.Komunikat);
            Assert.False(wynikUzytkownik2.CzyUdane);
        }
        [Fact]
        public async Task DodajUzytkownikaAsync_LoginZawieraSpacje_ZwracaKomunikatIFalse()
        {
            // Arrange
            var (admin, idRoli) = await PrzygotujAdminaAsync();
            var uzytkownik1 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA ", "test@email.com", "65061039163", idRoli);
            // Act
            var wynikUzytkownik1 = await _sut.DodajUzytkownikaAsync(uzytkownik1, admin);
            // Assert
            Assert.Equal("Login nie może zawierać spacji na początku ani na końcu.", wynikUzytkownik1.Komunikat);
            Assert.False(wynikUzytkownik1.CzyUdane);
        }
        [Fact]
        public async Task EdytujUzytkownikaAsync_LoginZawieraSpacje_ZwracaKomunikatIFalse()
        {
            // Arrange
            var (admin, idRoli) = await PrzygotujAdminaAsync();
            var uzytkownik1 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);
            var wynikUzytkownik1 = await _sut.DodajUzytkownikaAsync(uzytkownik1, admin);
            Assert.True(wynikUzytkownik1.CzyUdane, wynikUzytkownik1.Komunikat);

            var uzytkownik = await _userManager.FindByNameAsync("UżytkownikA");
            var zmieniony = NowyModel<EdytujUzytkownikaViewModel>("UżytkownikA ", "test1@email.com", "65061039163", idRoli);
            zmieniony.IdUzytkownika = uzytkownik.Id;

            // Act
            var wynik = await _sut.EdytujUzytkownikaAsync(zmieniony, admin);

            // Assert
            Assert.False(wynik.CzyUdane);
            Assert.Equal("Login nie może zawierać spacji na początku ani na końcu.", wynik.Komunikat);
        }
        [Fact]
        public async Task EdytujUzytkownikaAsync_LoginJestZajety_ZwracaKomunikatIFalse()
        {
            // Arrange
            var (admin, idRoli) = await PrzygotujAdminaAsync();
            var uzytkownik1 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);
            var wynikUzytkownik1 = await _sut.DodajUzytkownikaAsync(uzytkownik1, admin);
            Assert.True(wynikUzytkownik1.CzyUdane, wynikUzytkownik1.Komunikat);
            var uzytkownik2 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikB", "test1@email.com", "90051512340", idRoli);
            var wynikUzytkownik2 = await _sut.DodajUzytkownikaAsync(uzytkownik2, admin);
            Assert.True(wynikUzytkownik2.CzyUdane, wynikUzytkownik2.Komunikat);

            var uzytkownik = await _userManager.FindByNameAsync("UżytkownikA");
            var zmieniony = NowyModel<EdytujUzytkownikaViewModel>("UżytkownikB", "test@email.com", "65061039163", idRoli);
            zmieniony.IdUzytkownika = uzytkownik.Id;

            // Act
            var wynik = await _sut.EdytujUzytkownikaAsync(zmieniony, admin);

            // Assert
            Assert.False(wynik.CzyUdane);
            Assert.Equal("Użytkownik o takim loginie już istnieje.", wynik.Komunikat);
        }
        [Fact]
        public async Task EdytujUzytkownikaAsync_PeselZajety_ZwracaKomunikatIFalse()
        {
            // Arrange
            var (admin, idRoli) = await PrzygotujAdminaAsync();
            var uzytkownik1 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);
            var wynikUzytkownik1 = await _sut.DodajUzytkownikaAsync(uzytkownik1, admin);
            Assert.True(wynikUzytkownik1.CzyUdane, wynikUzytkownik1.Komunikat);
            var uzytkownik2 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikB", "test1@email.com", "90051512340", idRoli);
            var wynikUzytkownik2 = await _sut.DodajUzytkownikaAsync(uzytkownik2, admin);
            Assert.True(wynikUzytkownik2.CzyUdane, wynikUzytkownik2.Komunikat);

            var uzytkownik = await _userManager.FindByNameAsync("UżytkownikA");
            var zmieniony = NowyModel<EdytujUzytkownikaViewModel>("UżytkownikA", "test@email.com", "90051512340", idRoli);
            zmieniony.IdUzytkownika = uzytkownik.Id;

            // Act
            var wynik = await _sut.EdytujUzytkownikaAsync(zmieniony, admin);

            // Assert
            Assert.False(wynik.CzyUdane);
            Assert.Equal("Użytkownik o takim PESELu już istnieje.", wynik.Komunikat);
        }
        [Fact]
        public async Task DodajUzytkownikaAsync_PeselZajety_ZwracaKomunikatIFalse()
        {
            // Arrange
            var (admin, idRoli) = await PrzygotujAdminaAsync();
            var uzytkownik1 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikA", "test@email.com", "65061039163", idRoli);
            var wynikUzytkownik1 = await _sut.DodajUzytkownikaAsync(uzytkownik1, admin);
            Assert.True(wynikUzytkownik1.CzyUdane, wynikUzytkownik1.Komunikat);
            // Act
            var uzytkownik2 = NowyModel<DodajUzytkownikaViewModel>("UżytkownikB", "test1@email.com", "65061039163", idRoli);
            var wynik = await _sut.DodajUzytkownikaAsync(uzytkownik2, admin);

            // Assert
            Assert.False(wynik.CzyUdane);
            Assert.Equal("Użytkownik o takim PESELu już istnieje.", wynik.Komunikat);
        }
    }
}
