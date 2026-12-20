(function () {
  'use strict';

  angular.module('umbraco').controller('VediSMM.BackOfficeController', function ($http, $window, editorState, userService) {
    const vm = this;
    const content = editorState.current || {};
    let storageKey = null;
    let trackingDirty = false;

    const en = {
      audience: 'View audience report',
      vkButton: 'VK “Message community” button', vkHelp: 'Choose a VK ID community with messages enabled and add 1–10 photos to the draft in VediSMM.',
      name: 'VediSMM', intro: 'Use a published Umbraco page to create a social post.',
      content: 'Umbraco page ID', tracking: 'Links and UTM tags', shorten: 'Shorten links',
      shortenHelp: 'Create a separate short link for each network.', source: 'Add network source',
      sourceHelp: 'With shortening enabled, use utm_source or utm_term if the source already exists.',
      draft: 'Create draft in VediSMM', publish: 'Publish through VediSMM',
      publishHelp: 'This queues a post for one social account. To review it first, create a draft instead.',
      account: 'VediSMM account ID', confirm: 'I confirm publication to this account', queue: 'Queue publication',
      accounts: 'Connected accounts', calendar: 'Calendar', csv: 'Import CSV',
      draftCreated: 'Draft created. Nothing was published.', open: 'Open draft',
      queued: 'Publication queued.', pending: 'Sending…',
      inactive_account: 'Check the connected social account and reconnect it if requested.',
      invalid_token: 'Ask an administrator to update the VediSMM API token.',
      rate_limit_exceeded: 'VediSMM request limit reached. Check https://vedismm.ru/app/api.',
      insufficient_scope: 'Check the API token permissions in VediSMM.',
      content_missing: 'Enter the ID of a published Umbraco page.',
      provider_unavailable: 'The social network is temporarily unavailable. Try again later.',
      failed: 'Request not confirmed. Check VediSMM before retrying.'
    };
    const ru = {
      audience: 'Открыть отчёт об аудитории',
      vkButton: 'Кнопка ВК «Написать сообществу»', vkHelp: 'В черновике ВедиSMM выберите сообщество, подключённое через VK ID, включите сообщения в ВК и добавьте от 1 до 10 фото.',
      name: 'ВедиSMM', intro: 'Создайте пост для соцсетей из опубликованной страницы Umbraco.',
      content: 'ID страницы Umbraco', tracking: 'Ссылки и UTM-метки', shorten: 'Сокращать ссылки',
      shortenHelp: 'Для каждой площадки будет создана своя короткая ссылка.', source: 'Добавлять источник площадки',
      sourceHelp: 'Для коротких ссылок сеть попадёт в utm_source, а если он уже задан, в utm_term.',
      draft: 'Создать черновик в ВедиSMM', publish: 'Опубликовать через ВедиSMM',
      publishHelp: 'Пост встанет в очередь на отправку в один аккаунт. Для предварительной проверки создайте черновик.',
      account: 'ID аккаунта в ВедиSMM', confirm: 'Подтверждаю публикацию в этом аккаунте', queue: 'Поставить в очередь',
      accounts: 'Аккаунты', calendar: 'Календарь', csv: 'Импорт CSV',
      draftCreated: 'Черновик создан. В соцсетях ничего не опубликовано.', open: 'Открыть черновик',
      queued: 'Публикация поставлена в очередь.', pending: 'Отправляем…',
      inactive_account: 'Проверьте подключение аккаунта и при необходимости подключите его заново.',
      invalid_token: 'Попросите администратора обновить API-токен ВедиSMM.',
      rate_limit_exceeded: 'Превышен лимит запросов. Проверьте расход на https://vedismm.ru/app/api.',
      insufficient_scope: 'Проверьте права API-токена в ВедиSMM.',
      content_missing: 'Введите ID опубликованной страницы Umbraco.',
      provider_unavailable: 'Соцсеть временно недоступна. Попробуйте позже.',
      failed: 'Отправка не подтверждена. Перед повтором проверьте кабинет ВедиSMM.'
    };
    let userId = null;
    vm.t = en;
    vm.contentId = Number(content.id) || null;
    vm.message = '';
    vm.selectContent = function () {
      vm.confirmed = false;
      vm.actionUrl = null;
      vm.message = '';
      trackingDirty = false;
      storageKey = userId === null ? null : 'vedismm.tracking.' + userId + '.' + String(vm.contentId || 'new');
      vm.tracking = loadTracking(storageKey);
    };
    vm.actionUrl = null;
    vm.tracking = { shortenLinks: false, addSource: false };

    const storageKeyReady = userService.getCurrentUser().then(function (user) {
      userId = String(user.id);
      vm.t = /^ru(?:[-_]|$)/i.test(user.locale || user.language || 'en') ? ru : en;
      storageKey = 'vedismm.tracking.' + userId + '.' + String(vm.contentId || 'new');
      if (trackingDirty) {
        storeTracking(storageKey);
      } else {
        vm.tracking = loadTracking(storageKey);
      }
      return storageKey;
    }, function () {
      return null;
    });

    vm.trackingChanged = function () {
      trackingDirty = true;
      vm.tracking.shortenLinks = vm.tracking.shortenLinks === true;
      if (!vm.tracking.shortenLinks) {
        vm.tracking.addSource = false;
      } else {
        vm.tracking.addSource = vm.tracking.addSource === true;
      }
      storeTracking(storageKey);
    };

    vm.submit = function (action) {
      if (vm.busy || !['draft', 'publish'].includes(action)) return;
      const contentId = vm.contentId;
      if (!Number.isSafeInteger(contentId) || contentId <= 0) {
        vm.message = vm.t.content_missing;
        return;
      }
      const publish = action === 'publish';
      if (publish && vm.tracking.vkMessageButton) return;
      if (publish && (!vm.confirmed || !Number.isSafeInteger(vm.accountId) || vm.accountId <= 0)) return;
      const targets = publish ? [vm.accountId] : [];
      vm.confirmed = false;
      vm.trackingChanged();
      vm.actionUrl = null;
      vm.message = vm.t.pending;
      vm.busy = true;
      return storageKeyReady.then(function () {
        const keyUsed = storageKey;
        return $http.post('/umbraco/backoffice/vedismm/vedismm/submit', {
          contentId: contentId,
          action: action,
          selection: {
            accountIds: targets,
            groupIds: [],
            mediaIds: [],
            ...(vm.tracking.vkMessageButton === true ? { vkMessageButton: true } : {}),
            shortenLinks: vm.tracking.shortenLinks === true,
            addSource: vm.tracking.shortenLinks === true && vm.tracking.addSource === true
          }
        }).then(function (response) {
          const id = Number(response.data && (response.data.postId || response.data.PostId));
          if (!Number.isSafeInteger(id) || id < 1) {
            vm.message = vm.t.failed;
            return;
          }
          removeTracking(keyUsed);
          vm.message = publish ? vm.t.queued : vm.t.draftCreated;
          vm.actionLabel = publish ? vm.t.calendar : vm.t.open;
          vm.actionUrl = publish ? 'https://vedismm.ru/app/calendar' : 'https://vedismm.ru/app/posts/' + id + '/edit';
          return response;
        }, function (error) {
          const code = error.data && error.data.code;
          const known = ['rate_limit_exceeded', 'inactive_account', 'invalid_token', 'insufficient_scope', 'provider_unavailable', 'content_missing'];
          vm.message = known.includes(code) ? vm.t[code] : vm.t.failed;
          if (code === 'inactive_account') {
            vm.actionLabel = vm.t.accounts;
            vm.actionUrl = 'https://vedismm.ru/app/accounts';
          }
        });
      }).finally(function () { vm.busy = false; });
    };

    function loadTracking(key) {
      try {
        if (key === null) {
          return { shortenLinks: false, addSource: false };
        }
        const saved = angular.fromJson($window.sessionStorage.getItem(key) || '{}');
        const shortenLinks = saved.shortenLinks === true;
        return {
          ...(saved.vkMessageButton === true ? { vkMessageButton: true } : {}),
          shortenLinks: shortenLinks,
          addSource: shortenLinks && saved.addSource === true
        };
      } catch (error) {
        return { shortenLinks: false, addSource: false };
      }
    }

    function storeTracking(key) {
      try {
        if (key !== null) {
          $window.sessionStorage.setItem(key, angular.toJson({
            ...(vm.tracking.vkMessageButton === true ? { vkMessageButton: true } : {}),
            shortenLinks: vm.tracking.shortenLinks === true,
            addSource: vm.tracking.shortenLinks === true && vm.tracking.addSource === true
          }));
        }
      } catch (error) {
        // The controls still work if private browsing blocks session storage.
      }
    }

    function removeTracking(key) {
      try {
        if (key !== null) {
          $window.sessionStorage.removeItem(key);
        }
      } catch (error) {
        // A successful server submission remains successful if storage is blocked.
      }
    }
  });
}());
