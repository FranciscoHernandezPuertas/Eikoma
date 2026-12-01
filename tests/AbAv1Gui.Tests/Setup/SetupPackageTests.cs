using System.Buffers.Binary;
using AbAv1Gui.Setup.Engine;
using AbAv1Gui.Setup.Engine.Packaging;
using Xunit;

namespace AbAv1Gui.Tests.Setup;

/// <summary>Empaquetador, lector y validación de rutas (multiplataforma).</summary>
public class SetupPackageTests
{
    [Fact]
    public void Ida_y_vuelta_conserva_contenido_rutas_y_hashes()
    {
        using var temp = new TempDir();
        var setup = SetupTestKit.Build(temp.Path, "5.9.0");
        var reader = PackageReader.TryOpen(setup)!;

        Assert.Equal("5.9.0", reader.Manifest.Version);
        Assert.Equal(4096, reader.HostLength);
        Assert.Equal(SetupTestKit.Payload("5.9.0").Keys.Order(StringComparer.Ordinal), reader.Manifest.Files.Select(f => f.Path));
        foreach (var file in reader.Manifest.Files)
        {
            var target = Path.Combine(temp.Path, "out", file.Path.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            reader.Extract(file, target);
            Assert.Equal(SetupTestKit.Payload("5.9.0")[file.Path], File.ReadAllText(target));
        }
        reader.VerifyAll();
    }

    [Fact]
    public void Ejecutable_sin_payload_no_es_un_paquete()
    {
        using var temp = new TempDir();
        Assert.Null(PackageReader.TryOpen(SetupTestKit.WriteHost(temp.Path)));
    }

    [Fact]
    public void Paquete_truncado_no_se_acepta()
    {
        using var temp = new TempDir();
        var setup = SetupTestKit.Build(temp.Path, "1.0.0");
        var bytes = File.ReadAllBytes(setup);
        File.WriteAllBytes(setup, bytes[..^10]);
        Assert.Null(PackageReader.TryOpen(setup));
    }

    [Fact]
    public void Bloque_dañado_se_detecta_al_extraer()
    {
        using var temp = new TempDir();
        var setup = SetupTestKit.Build(temp.Path, "1.0.0");
        var reader = PackageReader.TryOpen(setup)!;
        var victim = reader.Manifest.Files.First(f => f.Path == "AbAv1Gui.dll");
        var bytes = File.ReadAllBytes(setup);
        bytes[reader.HostLength + victim.Offset + victim.Length / 2] ^= 0xFF;
        File.WriteAllBytes(setup, bytes);

        var target = Path.Combine(temp.Path, "x.dll");
        var error = Assert.Throws<SetupException>(() => reader.Extract(victim, target));
        Assert.Equal(SetupExitCode.CorruptPackage, error.Code);
        Assert.False(File.Exists(target));
    }

    [Fact]
    public void Manifest_alterado_sin_rehash_se_rechaza()
    {
        using var temp = new TempDir();
        var setup = SetupTestKit.Build(temp.Path, "1.0.0");
        var bytes = File.ReadAllBytes(setup);
        bytes[^(PackageFormat.TrailerSize + 20)] ^= 0x01;
        File.WriteAllBytes(setup, bytes);
        Assert.Equal(SetupExitCode.CorruptPackage, Assert.Throws<SetupException>(() => PackageReader.TryOpen(setup)).Code);
    }

    [Fact]
    public void Version_de_formato_futura_se_rechaza()
    {
        using var temp = new TempDir();
        var setup = SetupTestKit.Build(temp.Path, "1.0.0");
        var bytes = File.ReadAllBytes(setup);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(bytes.Length - PackageFormat.TrailerSize + 8), 2);
        File.WriteAllBytes(setup, bytes);
        var error = Assert.Throws<SetupException>(() => PackageReader.TryOpen(setup));
        Assert.Contains("no compatible", error.Message);
    }

    [Theory]
    [InlineData("../fuera.dll")]
    [InlineData("C:/Windows/evil.dll")]
    [InlineData("/abs.dll")]
    public void Manifest_con_ruta_peligrosa_y_hash_recalculado_se_rechaza(string evil)
    {
        using var temp = new TempDir();
        var setup = SetupTestKit.Build(temp.Path, "1.0.0");
        SetupTestKit.RewriteManifest(setup, m => m with
        {
            Files = m.Files.Select(f => f.Path == "AbAv1Gui.dll" ? f with { Path = evil } : f).ToList(),
        });
        Assert.Equal(SetupExitCode.CorruptPackage, Assert.Throws<SetupException>(() => PackageReader.TryOpen(setup)).Code);
    }

    [Fact]
    public void Tamaño_declarado_menor_corta_la_descompresion()
    {
        using var temp = new TempDir();
        var setup = SetupTestKit.Build(temp.Path, "1.0.0");
        SetupTestKit.RewriteManifest(setup, m => m with
        {
            Files = m.Files.Select(f => f.Path == "AbAv1Gui.dll" ? f with { Size = 10 } : f).ToList(),
        });
        var reader = PackageReader.TryOpen(setup)!;
        var file = reader.Manifest.Files.First(f => f.Path == "AbAv1Gui.dll");
        var error = Assert.Throws<SetupException>(() => reader.Extract(file, Path.Combine(temp.Path, "bomb")));
        Assert.Contains("mayor de lo declarado", error.Message);
    }

    [Fact]
    public void Hash_de_fichero_cambiado_se_detecta()
    {
        using var temp = new TempDir();
        var setup = SetupTestKit.Build(temp.Path, "1.0.0");
        SetupTestKit.RewriteManifest(setup, m => m with
        {
            Files = m.Files.Select(f => f.Path == SetupProductExe ? f with { Sha256 = new string('a', 64) } : f).ToList(),
        });
        var reader = PackageReader.TryOpen(setup)!;
        Assert.Throws<SetupException>(() => reader.VerifyAll());
    }

    [Fact]
    public void Paquete_firmado_se_lee_y_el_desinstalador_sale_sin_firma()
    {
        using var temp = new TempDir();
        var setup = SetupTestKit.Build(temp.Path, "1.0.0");
        // Simula signtool: relleno hasta 8 bytes + tabla de certificados al final y entrada de seguridad en la cabecera.
        var bytes = File.ReadAllBytes(setup).ToList();
        while (bytes.Count % 8 != 0) bytes.Add(0);
        var certOffset = bytes.Count;
        bytes.AddRange(new byte[256]);
        var signed = bytes.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(signed.AsSpan(SetupTestKit.SecurityEntry), (uint)certOffset);
        BinaryPrimitives.WriteUInt32LittleEndian(signed.AsSpan(SetupTestKit.SecurityEntry + 4), 256);
        File.WriteAllBytes(setup, signed);

        var reader = PackageReader.TryOpen(setup)!;
        reader.VerifyAll();
        var uninstaller = Path.Combine(temp.Path, "uninstall.exe");
        reader.CopyHost(uninstaller);
        var copy = File.ReadAllBytes(uninstaller);
        Assert.Equal(4096, copy.Length);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(copy.AsSpan(SetupTestKit.SecurityEntry)));
        Assert.Null(PackageReader.TryOpen(uninstaller));
    }

    [Fact]
    public void El_empaquetador_rechaza_rutas_reservadas_del_instalador()
    {
        using var temp = new TempDir();
        var files = SetupTestKit.Payload("1.0.0");
        files["uninstall/install.json"] = "{}";
        Assert.Throws<InvalidOperationException>(() => SetupTestKit.Build(temp.Path, "1.0.0", files));
    }

    [Theory]
    [InlineData("../x.dll")]
    [InlineData("a/../b.dll")]
    [InlineData("a/./b.dll")]
    [InlineData("a//b.dll")]
    [InlineData("/x.dll")]
    [InlineData("\\x.dll")]
    [InlineData("C:x.dll")]
    [InlineData("file.txt:stream")]
    [InlineData("CON")]
    [InlineData("dir/aux.txt")]
    [InlineData("nombre.")]
    [InlineData("nombre ")]
    [InlineData("a/b?.dll")]
    [InlineData("")]
    public void SafePath_rechaza_rutas_malformadas(string path)
    {
        Assert.Equal(SetupExitCode.CorruptPackage, Assert.Throws<SetupException>(() => SafePath.ValidateRelative(path)).Code);
    }

    [Theory]
    [InlineData("AbAv1Gui.exe", "AbAv1Gui.exe")]
    [InlineData("Assets\\i18n\\ja.json", "Assets/i18n/ja.json")]
    [InlineData("runtimes/win-arm64/native/av_libglesv2.dll", "runtimes/win-arm64/native/av_libglesv2.dll")]
    [InlineData("Archivo con espacios ñ.txt", "Archivo con espacios ñ.txt")]
    [InlineData("console.log.dll", "console.log.dll")]
    public void SafePath_acepta_rutas_normales(string path, string expected)
    {
        Assert.Equal(expected, SafePath.ValidateRelative(path));
    }

    [Fact]
    public void Combine_nunca_sale_de_la_raiz()
    {
        using var temp = new TempDir();
        Assert.Throws<SetupException>(() => SafePath.Combine(temp.Path, "../x"));
        Assert.StartsWith(temp.Path, SafePath.Combine(temp.Path, "a/b.dll"));
    }

    private const string SetupProductExe = AbAv1Gui.Setup.Engine.Product.ExeName;
}
