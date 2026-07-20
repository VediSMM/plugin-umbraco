(function () {
  'use strict';

  angular.module('umbraco').controller('VediSMM.BackOfficeController', function ($http, editorState) {
    const vm = this;
    vm.message = '';
    vm.submit = function (action) {
      const content = editorState.current || {};
      return $http.post('/umbraco/backoffice/vedismm/vedismm/submit', {
        contentId: content.id,
        action: action,
        selection: { accountIds: [], groupIds: [], mediaIds: [] }
      }).then(function (response) {
        vm.message = 'VediSMM request queued: ' + (response.data.requestId || response.data.status);
      });
    };
  });
}());
