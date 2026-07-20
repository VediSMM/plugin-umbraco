<?php

declare(strict_types=1);

$passed = 0;
$failed = 0;

function umbraco_check(string $name, bool $condition, mixed $detail = null): void
{
    global $passed, $failed;
    if ($condition) {
        $passed++;
        echo "  ✓ {$name}\n";
        return;
    }

    $failed++;
    echo "  ✗ FAIL: {$name}\n";
    if ($detail !== null) {
        echo '    - ' . json_encode($detail, JSON_UNESCAPED_SLASHES | JSON_UNESCAPED_UNICODE) . "\n";
    }
}

function umbraco_finish(): never
{
    global $passed, $failed;
    echo "\n----------------------------------------\n";
    echo "Passed: {$passed}, Failed: {$failed}\n";
    exit($failed > 0 ? 1 : 0);
}

$root = dirname(__DIR__);
$requiredFiles = [
    'src/VediSMM.Umbraco/VediSMM.Umbraco.csproj',
    'src/VediSMM.Umbraco/Composers/VediSMMComposer.cs',
    'src/VediSMM.Umbraco/Controllers/VediSMMController.cs',
    'src/VediSMM.Umbraco/Services/ContentMapper.cs',
    'src/VediSMM.Umbraco/Services/VediSMMGateway.cs',
    'src/VediSMM.Umbraco/Services/SubmissionService.cs',
    'src/VediSMM.Umbraco/Services/SettingsStore.cs',
    'src/VediSMM.Umbraco/Models/DraftInput.cs',
    'src/VediSMM.Umbraco/App_Plugins/VediSMM/package.manifest',
    'src/VediSMM.Umbraco/App_Plugins/VediSMM/backoffice/vedismm.html',
    'src/VediSMM.Umbraco/App_Plugins/VediSMM/backoffice/vedismm.controller.js',
];
foreach ($requiredFiles as $file) {
    umbraco_check("{$file} exists", is_file($root . '/' . $file));
}

$project = is_file($root . '/src/VediSMM.Umbraco/VediSMM.Umbraco.csproj') ? (string) file_get_contents($root . '/src/VediSMM.Umbraco/VediSMM.Umbraco.csproj') : '';
umbraco_check('project declares NuGet package metadata',
    str_contains($project, '<PackageId>VediSMM.Umbraco</PackageId>')
    && str_contains($project, '<TargetFramework>net8.0</TargetFramework>')
    && str_contains($project, 'Umbraco.Cms.Web.BackOffice')
    && str_contains($project, '<PackageTags>umbraco;vedismm;smm;social-media</PackageTags>'));

$manifest = is_file($root . '/src/VediSMM.Umbraco/App_Plugins/VediSMM/package.manifest') ? (string) file_get_contents($root . '/src/VediSMM.Umbraco/App_Plugins/VediSMM/package.manifest') : '';
umbraco_check('package manifest registers dashboard and language assets',
    str_contains($manifest, '"packageName": "VediSMM"')
    && str_contains($manifest, 'vedismm.controller.js')
    && str_contains($manifest, 'dashboard'));

$mapper = is_file($root . '/src/VediSMM.Umbraco/Services/ContentMapper.cs') ? (string) file_get_contents($root . '/src/VediSMM.Umbraco/Services/ContentMapper.cs') : '';
umbraco_check('content mapper normalizes IPublishedContent into draft input',
    str_contains($mapper, 'IPublishedContent')
    && str_contains($mapper, 'HtmlDecode')
    && str_contains($mapper, 'StripHtml')
    && str_contains($mapper, '["source_type"] = "content"'));

$idempotency = is_file($root . '/src/VediSMM.Umbraco/Services/Idempotency.cs') ? (string) file_get_contents($root . '/src/VediSMM.Umbraco/Services/Idempotency.cs') : '';
umbraco_check('idempotency key format matches CMS contract',
    str_contains($idempotency, 'cms:{installId}:umbracoContent:{contentId}:{versionId}:{action}'));

$controller = is_file($root . '/src/VediSMM.Umbraco/Controllers/VediSMMController.cs') ? (string) file_get_contents($root . '/src/VediSMM.Umbraco/Controllers/VediSMMController.cs') : '';
umbraco_check('controller requires backoffice auth and antiforgery',
    str_contains($controller, 'BackOfficeAccess')
    && str_contains($controller, 'ValidateAntiForgeryToken'));

$settings = is_file($root . '/src/VediSMM.Umbraco/Services/SettingsStore.cs') ? (string) file_get_contents($root . '/src/VediSMM.Umbraco/Services/SettingsStore.cs') : '';
umbraco_check('settings store keeps token out of package export',
    str_contains($settings, 'SaveApiTokenAsync')
    && str_contains($settings, 'VediSMM:ApiToken')
    && str_contains($settings, 'RedactTokenForExport'));

umbraco_finish();
