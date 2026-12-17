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
    'src/VediSMM.Umbraco/buildTransitive/VediSMM.Umbraco.targets',
    'src/VediSMM.Umbraco/App_Plugins/VediSMM/Lang/ru.xml',
    'src/VediSMM.Umbraco/App_Plugins/VediSMM/Lang/en.xml',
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
    'tests/BackOfficeControllerTest.mjs',
    'tests/VediSMM.Umbraco.Tests/TrackingSubmissionTests.cs',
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
umbraco_check('project maps portable deterministic debug paths',
    str_contains($project, '<ContinuousIntegrationBuild>true</ContinuousIntegrationBuild>')
    && str_contains($project, '<PublishRepositoryUrl>true</PublishRepositoryUrl>'));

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
    str_contains($controller, 'UmbracoAuthorizedApiController')
    && str_contains($controller, 'BackOfficeAccess')
    && str_contains($controller, 'ValidateAngularAntiForgeryToken'));

$settings = is_file($root . '/src/VediSMM.Umbraco/Services/SettingsStore.cs') ? (string) file_get_contents($root . '/src/VediSMM.Umbraco/Services/SettingsStore.cs') : '';
umbraco_check('settings store keeps token out of package export',
    str_contains($settings, 'SaveApiTokenAsync')
    && str_contains($settings, 'VediSMM:ApiToken')
    && str_contains($settings, 'RedactTokenForExport'));

$model = (string) file_get_contents($root . '/src/VediSMM.Umbraco/Models/DraftInput.cs');
$submission = (string) file_get_contents($root . '/src/VediSMM.Umbraco/Services/SubmissionService.cs');
$gateway = (string) file_get_contents($root . '/src/VediSMM.Umbraco/Services/VediSMMGateway.cs');
$controllerScript = (string) file_get_contents($root . '/src/VediSMM.Umbraco/App_Plugins/VediSMM/backoffice/vedismm.controller.js');
$dashboard = (string) file_get_contents($root . '/src/VediSMM.Umbraco/App_Plugins/VediSMM/backoffice/vedismm.html');

umbraco_check('draft JSON owns only nested tracking options with false defaults',
    str_contains($model, 'JsonPropertyName("options")')
    && str_contains($model, 'JsonPropertyName("tracking")')
    && str_contains($model, 'JsonPropertyName("shorten_links")')
    && str_contains($model, 'JsonPropertyName("add_source")')
    && substr_count($model, '= false') >= 2
    && !str_contains($model, 'JsonPropertyName("short_url")'));

umbraco_check('production submission carries normalized tracking through mapper to HTTP JSON',
    str_contains($mapper, 'NormalizeEnabled')
    && str_contains($mapper, 'ShortenLinks')
    && str_contains($mapper, 'AddSource')
    && str_contains($submission, 'request.Selection')
    && str_contains($gateway, 'JsonContent.Create(draftInput)'));

umbraco_check('backoffice exposes two accessible dependent opt-in controls',
    str_contains($dashboard, 'id="vedismm-shorten-links"')
    && str_contains($dashboard, 'id="vedismm-add-source"')
    && str_contains($dashboard, 'aria-describedby="vedismm-shorten-help"')
    && str_contains($dashboard, 'aria-describedby="vedismm-source-help"')
    && str_contains($dashboard, 'ng-disabled="!vm.tracking.shortenLinks"')
    && str_contains($controllerScript, 'addSource = false'));

umbraco_check('tracking choice is repopulated and sent as strict booleans',
    str_contains($controllerScript, 'sessionStorage')
    && str_contains($controllerScript, 'userService.getCurrentUser()')
    && str_contains($controllerScript, 'String(user.id)')
    && str_contains($controllerScript, 'removeItem(key)')
    && str_contains($controllerScript, 'shortenLinks: vm.tracking.shortenLinks === true')
    && str_contains($controllerScript, 'addSource: vm.tracking.shortenLinks === true && vm.tracking.addSource === true')
    && str_contains($controllerScript, 'return storageKeyReady.then'));

$englishDocs = (string) file_get_contents($root . '/README.md') . (string) file_get_contents($root . '/docs/en/guide.md');
$russianDocs = (string) file_get_contents($root . '/README.ru.md') . (string) file_get_contents($root . '/docs/ru/guide.md');
umbraco_check('English and Russian docs state exact server UTM precedence and client boundary',
    str_contains($englishDocs, 'adds `utm_source=<network>` and preserves')
    && str_contains($englishDocs, 'replaces all existing')
    && str_contains($englishDocs, '`utm_term` values')
    && str_contains($englishDocs, 'URLs unchanged')
    && str_contains($russianDocs, 'добавляется `utm_source=<network>`')
    && str_contains($russianDocs, 'все значения `utm_term` заменяются')
    && str_contains($russianDocs, 'URL без изменений'));

umbraco_finish();
