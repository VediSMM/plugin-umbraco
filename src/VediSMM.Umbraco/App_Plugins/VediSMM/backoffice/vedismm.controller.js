(function () {
  'use strict';

  angular.module('umbraco').controller('VediSMM.BackOfficeController', function ($http, $window, editorState, userService) {
    const vm = this;
    const content = editorState.current || {};
    let storageKey = null;
    let trackingDirty = false;

    vm.message = '';
    vm.actionUrl = null;
    vm.tracking = { shortenLinks: false, addSource: false };

    const storageKeyReady = userService.getCurrentUser().then(function (user) {
      storageKey = 'vedismm.tracking.' + String(user.id) + '.' + String(content.id || 'new');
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
      vm.trackingChanged();
      vm.actionUrl = null;
      return storageKeyReady.then(function (keyUsed) {
        return $http.post('/umbraco/backoffice/vedismm/vedismm/submit', {
          contentId: content.id,
          action: action,
          selection: {
            accountIds: [],
            groupIds: [],
            mediaIds: [],
            shortenLinks: vm.tracking.shortenLinks === true,
            addSource: vm.tracking.shortenLinks === true && vm.tracking.addSource === true
          }
        }).then(function (response) {
          removeTracking(keyUsed);
          vm.message = 'VediSMM request queued: ' + (response.data.requestId || response.data.status);
          return response;
        }, function (error) {
          const code = error.data && error.data.code;
          if (code === 'inactive_account') {
            vm.message = 'Check the connected social account and reconnect it if requested.';
            vm.actionUrl = 'https://vedismm.ru/app/accounts';
          } else if (code === 'invalid_token') {
            vm.message = 'VediSMM rejected the API token. Update it in the integration settings.';
          } else if (code === 'insufficient_scope') {
            vm.message = 'Check the API token permissions in VediSMM.';
          } else if (code === 'provider_unavailable') {
            vm.message = 'The social network is temporarily unavailable. Try again later.';
          } else {
            vm.message = 'VediSMM could not send the content. Check the integration settings and try again.';
          }
        });
      });
    };

    function loadTracking(key) {
      try {
        if (key === null) {
          return { shortenLinks: false, addSource: false };
        }
        const saved = angular.fromJson($window.sessionStorage.getItem(key) || '{}');
        const shortenLinks = saved.shortenLinks === true;
        return {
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
