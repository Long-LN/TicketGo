(function ($) {
    'use strict';
    const root = $('#venuePage');
    if (!root.length) return;
    const token = root.find('input[name="__RequestVerificationToken"]').val();
    let page = 1, fromDate = '', toDate = '', listRequest, editRequest, searchTimer;
    let deleteId = 0, deleteName = '', busy = false;
    let listVersion = 0;
    let listKeyword = '';
    function message(text, success) {
        $('#venueMessage').text(text || '').prop('hidden', !text).toggleClass('venue-success', !!success);
    }
    function errorText(xhr) {
        return xhr.responseJSON?.Description || (xhr.status === 403 ? 'Bạn không có quyền thực hiện thao tác này.' : 'Không thể hoàn thành yêu cầu. Vui lòng thử lại.');
    }
    function loadList(targetPage) {
        clearTimeout(searchTimer);
        page = Math.max(1, targetPage || 1);
        const keyword = $('#venueSearchInput').val();
        if (keyword !== listKeyword) page = 1;
        listKeyword = keyword;
        const version = ++listVersion;
        if (listRequest) listRequest.abort();
        $('#venueList').attr('aria-busy', 'true');
        listRequest = $.ajax({ url: root.data('list-url'), data: {
            Keyword: keyword, Status: $('#venueStatusFilter').val(),
            FromDate: fromDate, ToDate: toDate, PageIndex: page, PageSize: 10
        }}).done(function (html) {
            if (version !== listVersion) return;
            // Authentication redirects must not be rendered as a successful list.
            if (typeof html !== 'string' || !html.includes('id="venueTable"')) {
                $('#venueList').empty(); message('Không tải được danh sách địa điểm. Vui lòng kiểm tra phiên đăng nhập.'); return;
            }
            $('#venueList').html(html);
            const lastPage = Number($('#venueTable').attr('data-pages'));
            if (page > lastPage && lastPage >= 1) { loadList(lastPage); return; }
            $('.venue-paging').html(Wp1Pagination.render($('.venue-paging').attr('data-total'), page, 10));
            updateHallPreviews();
        }).fail(function (xhr, status) {
            if (status !== 'abort' && version === listVersion) { $('#venueList').empty(); message(errorText(xhr)); }
        }).always(function () { if (version === listVersion) $('#venueList').attr('aria-busy', 'false'); });
    }
    $('#venueFilters').on('submit', function (e) { e.preventDefault(); clearTimeout(searchTimer); message(''); loadList(1); });
    $('#venueSearchInput').on('input', function () {
        clearTimeout(searchTimer);
        listVersion++;
        if (listRequest) listRequest.abort();
        searchTimer = setTimeout(function () { message(''); loadList(1); }, 300);
    });
    $('#venueStatusFilter').on('change', function () { message(''); loadList(1); });
    $('#venueDateRange').daterangepicker({
        parentEl: '#venuePage', autoUpdateInput: false, opens: 'left', linkedCalendars: true,
        locale: { format: 'DD/MM/YYYY', applyLabel: 'ÁP DỤNG', cancelLabel: 'XÓA LỌC', firstDay: 1,
            daysOfWeek: ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'],
            monthNames: ['Tháng 1','Tháng 2','Tháng 3','Tháng 4','Tháng 5','Tháng 6','Tháng 7','Tháng 8','Tháng 9','Tháng 10','Tháng 11','Tháng 12'] }
    }).on('show.daterangepicker', function (e, picker) {
        picker.container.find('.cancelBtn').toggle(Boolean(fromDate || toDate));
    }).on('apply.daterangepicker', function (e, picker) {
        fromDate = picker.startDate.format('DD/MM/YYYY'); toDate = picker.endDate.format('DD/MM/YYYY');
        $('#venueRangeText').text(fromDate + ' - ' + toDate); message(''); loadList(1);
    }).on('cancel.daterangepicker', function (e, picker) {
        if (!fromDate && !toDate) return;
        picker.setStartDate(moment());
        picker.setEndDate(moment());
        fromDate = ''; toDate = '';
        $('#venueRangeText').text('Tất cả thời gian');
        clearTimeout(searchTimer); message(''); loadList(1);
    });
    $('#venueList').on('click', '[data-page]', function () { if (this.disabled) return; message(''); loadList(Number($(this).data('page'))); });
    function updateHallPreviews() {
        root.find('.venue-hall-list').each(function () {
            const preview = this.querySelector('.venue-hall-names');
            const toggle = this.querySelector('.venue-hall-toggle');
            if (toggle.getAttribute('aria-expanded') !== 'true') {
                toggle.hidden = preview.scrollHeight <= preview.clientHeight + 1;
            }
        });
    }
    $('#venueList').on('click', '.venue-hall-toggle', function () {
        const expanded = this.getAttribute('aria-expanded') !== 'true';
        const preview = document.getElementById(this.getAttribute('aria-controls'));
        preview.classList.toggle('is-expanded', expanded);
        this.setAttribute('aria-expanded', String(expanded));
        this.textContent = expanded ? 'Thu gọn' : 'Xem thêm';
    });
    $(window).on('resize.venueHallPreview', updateHallPreviews);
    function openForm(venue) {
        const editing = venue.VenueID > 0;
        $('#venueID').val(venue.VenueID);
        $('#venueInputName').val(venue.VenueName);
        $('#venueInputAddress').val(venue.VenueAddr);
        $('#venueInputStatus').val(venue.Status);
        $('#addVenueModalTitle').text(editing ? 'CHỈNH SỬA ĐỊA ĐIỂM' : 'THÊM MỚI ĐỊA ĐIỂM');
        $('#venueFormError').text('').prop('hidden', true);
        $('#addVenueModal').modal('show');
    }
    $('#addVenueModal').on('shown.bs.modal', function () { $('#venueInputName').trigger('focus'); });
    $('#venueAdd').on('click', function () {
        if (editRequest) editRequest.abort();
        openForm({ VenueID: 0, VenueName: '', VenueAddr: '', Status: 'ACTIVE' });
    });
    $('#venueList').on('click', '[data-edit]', function () {
        if (editRequest) editRequest.abort();
        const id = Number($(this).data('edit'));
        editRequest = $.getJSON(root.data('detail-url'), { VenueID: id }).done(function (result) {
            if (result.ResponseCode !== 1 || !result.Data?.Venue) { message(result.Description || 'Không tải được địa điểm.'); return; }
            openForm(result.Data.Venue);
        }).fail(function (xhr, status) { if (status !== 'abort') message(errorText(xhr)); });
    });
    function setBusy(modal, value) {
        busy = value;
        $(modal).find('button').prop('disabled', value);
    }
    $('.venue-modal').on('hide.bs.modal', function (e) { if (busy) e.preventDefault(); });
    $('#venueForm').on('submit', function (e) {
        e.preventDefault();
        if (busy || !this.reportValidity()) return;
        const id = Number($('#venueID').val());
        setBusy('#addVenueModal', true);
        $('#venueFormError').prop('hidden', true);
        $.ajax({ url: root.data(id > 0 ? 'update-url' : 'create-url'), method: 'POST', dataType: 'json',
            headers: { 'X-CSRF-TOKEN': token }, data: { VenueID: id, VenueName: $('#venueInputName').val(), VenueAddr: $('#venueInputAddress').val(), Status: $('#venueInputStatus').val() }
        }).done(function (result) {
            if (result.ResponseCode !== 1) {
                $('#venueFormError').text(result.Description || 'Chưa lưu được địa điểm.').prop('hidden', false);
                if (result.Extend === 'VENUE_METADATA_SAVED') loadList(page);
                return;
            }
            setBusy('#addVenueModal', false); $('#addVenueModal').modal('hide');
            message(result.Description || 'Đã lưu thông tin địa điểm thành công!', true); loadList(id > 0 ? page : 1);
        }).fail(function (xhr) { $('#venueFormError').text(errorText(xhr)).prop('hidden', false); })
          .always(function () { setBusy('#addVenueModal', false); });
    });
    $('#venueList').on('click', '[data-delete]', function () {
        deleteId = Number($(this).data('delete')); deleteName = $(this).attr('data-name');
        $('#venueDeleteError').text('').prop('hidden', true); $('#deleteVenueModal').modal('show');
    });
    $('#venueDeleteConfirm').on('click', function () {
        if (busy || deleteId <= 0) return;
        setBusy('#deleteVenueModal', true);
        $.ajax({ url: root.data('delete-url'), method: 'POST', dataType: 'json', headers: { 'X-CSRF-TOKEN': token }, data: { VenueID: deleteId } })
          .done(function (result) {
              if (result.ResponseCode !== 1) { $('#venueDeleteError').text(result.Description || 'Chưa xóa được địa điểm.').prop('hidden', false); return; }
              setBusy('#deleteVenueModal', false); $('#deleteVenueModal').modal('hide');
              message(result.Description || 'Đã xóa địa điểm "' + deleteName + '" thành công!', true);
              const lastRow = $('#venueTable tbody tr[data-status]').length === 1;
              loadList(lastRow && page > 1 ? page - 1 : page);
          }).fail(function (xhr) { $('#venueDeleteError').text(errorText(xhr)).prop('hidden', false); })
            .always(function () { setBusy('#deleteVenueModal', false); });
    });
    loadList(1);
})(jQuery);
