<?php

declare(strict_types=1);

$root = dirname(__DIR__);
$files = [];
foreach (['src', 'tests'] as $directory) {
    $path = $root . '/' . $directory;
    if (!is_dir($path)) {
        continue;
    }
    $iterator = new RecursiveIteratorIterator(new RecursiveDirectoryIterator($path));
    foreach ($iterator as $file) {
        if ($file->isFile() && in_array($file->getExtension(), ['cs', 'json', 'html', 'js', 'php'], true)) {
            $files[] = $file->getPathname();
        }
    }
}
sort($files, SORT_STRING);
foreach ($files as $file) {
    $contents = (string) file_get_contents($file);
    if (trim($contents) === '') {
        echo "Empty file: {$file}\n";
        exit(1);
    }
    $forbiddenFixture = 'secret' . '-token';
    if ($file !== $root . '/src/VediSMM.Umbraco/App_Plugins/VediSMM/package.manifest' && str_contains($contents, $forbiddenFixture)) {
        echo "Secret fixture leaked into package source: {$file}\n";
        exit(1);
    }
}

$sourceFiles = array_values(array_filter(
    $files,
    static fn (string $file): bool => str_starts_with($file, $root . '/src/')
));
$allSource = implode("\n", array_map(static fn (string $file): string => (string) file_get_contents($file), $sourceFiles));
foreach (['generatedLinks', 'shortUrl', 'rewriteUrl', 'URLSearchParams'] as $forbiddenTrackingState) {
    if (str_contains($allSource, $forbiddenTrackingState)) {
        echo "Forbidden client URL/link state found: {$forbiddenTrackingState}\n";
        exit(1);
    }
}

$controller = (string) file_get_contents($root . '/src/VediSMM.Umbraco/Controllers/VediSMMController.cs');
if (!str_contains($controller, 'UmbracoAuthorizedApiController') || !str_contains($controller, 'BackOfficeAccess') || !str_contains($controller, 'ValidateAngularAntiForgeryToken')) {
    echo "Native Umbraco authorization or anti-forgery convention missing\n";
    exit(1);
}

$composer = (string) file_get_contents($root . '/src/VediSMM.Umbraco/Composers/VediSMMComposer.cs');
if (!str_contains($composer, 'settings.ApiBaseUri') || !str_contains($allSource, 'settingsStore.ApiToken')) {
    echo "Configured API base URL/token does not reach the HTTP gateway\n";
    exit(1);
}

$requiredTrackingMarkers = [
    'src/VediSMM.Umbraco/Models/DraftInput.cs' => ['JsonPropertyName("options")', 'JsonPropertyName("tracking")', 'JsonPropertyName("shorten_links")', 'JsonPropertyName("add_source")'],
    'src/VediSMM.Umbraco/Services/ContentMapper.cs' => ['NormalizeEnabled', 'shortenLinks &&'],
    'src/VediSMM.Umbraco/App_Plugins/VediSMM/backoffice/vedismm.controller.js' => ['sessionStorage', 'userService.getCurrentUser()', 'String(user.id)', 'removeItem(key)', 'return storageKeyReady.then', 'shortenLinks === true && vm.tracking.addSource === true'],
    'src/VediSMM.Umbraco/App_Plugins/VediSMM/backoffice/vedismm.html' => ['aria-describedby="vedismm-shorten-help"', 'aria-describedby="vedismm-source-help"', 'ng-disabled="!vm.tracking.shortenLinks"'],
];
foreach ($requiredTrackingMarkers as $relativePath => $markers) {
    $contents = (string) file_get_contents($root . '/' . $relativePath);
    foreach ($markers as $marker) {
        if (!str_contains($contents, $marker)) {
            echo "Missing tracking contract marker {$marker} in {$relativePath}\n";
            exit(1);
        }
    }
}
echo 'Static analysis checked ' . count($files) . " source files.\n";
