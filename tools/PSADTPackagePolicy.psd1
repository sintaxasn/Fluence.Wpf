@{
    Revision = '18b4ca38316fb5e1e0605092cc3e2d557f7e319a'

    # Directory.Packages.props in PSAppDeployToolkit/PSAppDeployToolkit.
    Packages = @{
        'Meziantou.Analyzer' = '3.0.290'
        'Meziantou.Polyfill' = '1.0.165'
        'Microsoft.Bcl.Cryptography' = '10.0.12'
        'Microsoft.CodeAnalysis.BannedApiAnalyzers' = '5.6.0'
        'Microsoft.CodeAnalysis.CSharp' = '[4.13.0,4.14.0)'
        'Microsoft.Extensions.StaticAnalysis' = '10.10.0'
        'Microsoft.NET.ILLink.Tasks' = '[8.0.31,9.0.0)'
        'Microsoft.NET.Test.Sdk' = '18.10.1'
        'Microsoft.NETFramework.ReferenceAssemblies' = '1.0.3'
        'Microsoft.PowerShell.SDK' = '[7.4.20,7.5.0)'
        'Microsoft.Testing.Extensions.CodeCoverage' = '18.11.2'
        'Microsoft.Testing.Extensions.TrxReport' = '2.4.1'
        'Microsoft.Windows.CsWin32' = '0.3.335'
        'Microsoft.Windows.SDK.Contracts' = '10.0.28000.2705'
        'PowerShellStandard.Library' = '5.1.1'
        'Roslynator.Analyzers' = '5.0.0'
        'System.Collections.Immutable' = '10.0.12'
        'System.Drawing.Common' = '[8.0.31,9.0.0)'
        'System.IO.Packaging' = '[8.0.1,9.0.0)'
        'System.Linq.AsyncEnumerable' = '10.0.12'
        'System.Memory' = '4.6.3'
        'System.Runtime.CompilerServices.Unsafe' = '6.1.2'
        'System.ServiceProcess.ServiceController' = '[8.0.1,9.0.0)'
        'System.Text.Encoding.CodePages' = '10.0.12'
        'xunit.runner.visualstudio' = '4.0.0'
        'xunit.v3' = '4.0.1'
    }

    # Additional pins in vendor/Fluence.Wpf/Directory.Packages.props.
    VendoredOnly = @{
        'CommunityToolkit.Mvvm' = '8.4.2'
        'Microsoft.Bcl.Memory' = '10.0.12'
        'Microsoft.Build.Tasks.Git' = '10.0.401'
        'Microsoft.CodeAnalysis.PublicApiAnalyzers' = '5.6.0'
        'Microsoft.SourceLink.GitHub' = '10.0.401'
    }

    # Transitive versions in the vendored Fluence library SourceLink graph.
    SourceLinkDependencies = @{
        'Microsoft.SourceLink.Common' = '10.0.401'
        'System.IO.Hashing' = '10.0.12'
    }

    # Approved for standalone Fluence only. PSADT builds continue to use the host versions.
    Standalone = @{
        'Meziantou.Analyzer' = '3.0.344'
        'Meziantou.Polyfill' = '1.0.174'
    }
}
