window.ContactSubmissions = {
    currentPage: 1,
    pageSize: 20,

    init: function () {
        this.loadData();
    },

    loadData: function (pageIndex = 1) {
        this.currentPage = pageIndex;
        var requestData = {
            Keyword: $.trim($('#filterKeyword').val()),
            FormType: $('#filterFormType').val(),
            Status: $('#filterStatus').val(),
            FromDate: $('#filterFromDate').val(),
            ToDate: $('#filterToDate').val(),
            PageSize: this.pageSize,
            PageIndex: this.currentPage
        };

        AjaxHelper.loadPartial(UrlRoot + "SystemManage/ContactSubmissionManage_Partial", requestData, "tbodyContactSubmissions", function () {
            // Cập nhật các ô KPI Dashboard từ hidden fields trả về trong partial view
            var totalRecords = parseInt($('#hdfTotalRecords').val()) || 0;
            var totalPending = parseInt($('#hdfTotalPending').val()) || 0;
            var totalContacted = parseInt($('#hdfTotalContacted').val()) || 0;

            $('#kpiTotalRecords').text(totalRecords);
            $('#kpiTotalPending').text(totalPending);
            $('#kpiTotalContacted').text(totalContacted);

            // Render phân trang
            if (typeof UIHelper !== 'undefined' && UIHelper.renderPagination) {
                UIHelper.renderPagination(totalRecords, ContactSubmissions.pageSize, ContactSubmissions.currentPage, "paginationContactSubmissions", function(page) {
                    ContactSubmissions.loadData(page);
                });
            } else if (typeof Pagination !== 'undefined' && Pagination.render) {
                Pagination.render('paginationContactSubmissions', totalRecords, ContactSubmissions.pageSize, ContactSubmissions.currentPage, 'ContactSubmissions.loadData');
            }
        });
    },

    renderKPI: function(data) {
        if(!data) return;
        $('#kpiTotalRecords').text(data.TotalRecords || 0);
        $('#kpiTotalPending').text(data.TotalPending || 0);
        $('#kpiTotalContacted').text(data.TotalContacted || 0);
    },

    renderTable: function (list) {
        var tbody = $('#tbodyContactSubmissions');
        tbody.empty();

        if (!list || list.length === 0) {
            tbody.append('<tr><td colspan="7" class="text-center text-muted">Không có dữ liệu yêu cầu liên hệ nào.</td></tr>');
            return;
        }

        var html = '';
        $.each(list, function (i, item) {
            var stt = (ContactSubmissions.currentPage - 1) * ContactSubmissions.pageSize + i + 1;
            
            var formTypeBadge = '';
            var formTypeStyle = 'border-radius: 20px; padding: 6px 12px; white-space: nowrap;';
            if (item.FormType == 'CONSULT_HOMEPAGE') {
                formTypeBadge = '<span class="badge" style="background-color: #d1fae5; color: #065f46; border: 1px solid #10b981; ' + formTypeStyle + '">' + item.FormTypeDisplay + '</span>';
            } else if (item.FormType == 'TRAINING') {
                formTypeBadge = '<span class="badge" style="background-color: #dbeafe; color: #1e40af; border: 1px solid #3b82f6; ' + formTypeStyle + '">' + item.FormTypeDisplay + '</span>';
            } else if (item.FormType == 'RECRUITMENT') {
                formTypeBadge = '<span class="badge" style="background-color: #f3e8ff; color: #6b21a8; border: 1px solid #a855f7; ' + formTypeStyle + '">' + item.FormTypeDisplay + '</span>';
            } else {
                formTypeBadge = '<span class="badge badge-secondary" style="' + formTypeStyle + '">' + item.FormTypeDisplay + '</span>';
            }

            var contentHtml = '<div style="font-size: 13px;">';
            if (item.FormType == 'CONSULT_HOMEPAGE' && item.InterestedProject) {
                contentHtml += '<b>Dự án:</b> ' + item.InterestedProject + '<br>';
            } else if (item.FormType == 'TRAINING' && item.InterestedCourse) {
                contentHtml += '<b>Khóa học:</b> ' + item.InterestedCourse + '<br>';
            } else if (item.FormType == 'RECRUITMENT') {
                contentHtml += '<b>Vị trí:</b> ' + (item.AppliedPosition || 'Chưa cập nhật') + '<br>';
                if (item.CvFileUrl) {
                    contentHtml += '<a href="' + item.CvFileUrl + '" target="_blank" class="text-danger"><i class="fas fa-file-pdf"></i> Xem CV đính kèm</a><br>';
                }
            }
            if (item.Message) {
                contentHtml += '<span class="text-muted">Lời nhắn:</span> ' + item.Message;
            }
            contentHtml += '</div>';

            var statusStyle = item.Status == 'PENDING' ? 
                'color: var(--cms-warning); border: 1px solid #f59e0b; border-radius: 20px; padding: 4px 10px; font-weight: 600; background: var(--cms-card); display: inline-block; white-space: nowrap;' :
                'color: var(--cms-success); border: 1px solid #10b981; border-radius: 20px; padding: 4px 10px; font-weight: 600; background: var(--cms-card); display: inline-block; white-space: nowrap;';
            var statusBadge = '<span style="' + statusStyle + '">' + (item.StatusDisplay || (item.Status == 'PENDING' ? 'Chưa liên hệ' : 'Đã liên hệ')) + '</span>';

            var historyHtml = '';
            if (item.Status == 'CONTACTED') {
                historyHtml = '<div style="font-size:11px; margin-top:4px;" class="text-muted">Bởi: ' + (item.ContactedBy || 'Admin') + '</div>';
            }

            var safeAdminNote = (item.AdminNote || '').replace(/'/g, "\\'");
            var actionHtml = '';
            if (item.Status == 'PENDING') {
                actionHtml += '<button class="btn btn-sm mb-1" style="background: linear-gradient(180deg, #d33c1c 0%, #b22c00 100%); color: #fff; font-weight: 600; border-radius: 6px; box-shadow: 0 2px 4px rgba(211,60,28,.3); white-space: nowrap; width: 100%;" onclick="ContactSubmissions.openUpdateModal(' + item.SubmissionId + ', \'CONTACTED\', \'' + safeAdminNote + '\')"><i class="fas fa-check mr-1"></i> Đã liên hệ</button><br>';
            } else {
                actionHtml += '<button class="btn btn-sm mb-1" style="background: transparent; color: var(--cms-gold-text); border: 1px solid #b48529; font-weight: 600; border-radius: 6px; white-space: nowrap; width: 100%;" onclick="ContactSubmissions.openUpdateModal(' + item.SubmissionId + ', \'PENDING\', \'' + safeAdminNote + '\')"><i class="fas fa-undo mr-1"></i> Đổi chưa liên hệ</button><br>';
            }
            actionHtml += '<button class="btn btn-sm btn-outline-danger" style="width: 100%;" title="Xóa" onclick="ContactSubmissions.deleteRecord(' + item.SubmissionId + ')"><i class="fas fa-trash"></i> Xóa</button>';

            var createdDate = item.CreatedDate;
            if (createdDate && createdDate.indexOf('T') > -1) {
                var d = new Date(createdDate);
                createdDate = ('0' + d.getDate()).slice(-2) + '/' + ('0' + (d.getMonth() + 1)).slice(-2) + '/' + d.getFullYear() + ' ' + ('0' + d.getHours()).slice(-2) + ':' + ('0' + d.getMinutes()).slice(-2);
            }

            html += '<tr>' +
                '<td class="text-center">' + stt + '</td>' +
                '<td class="text-center">' + createdDate + '</td>' +
                '<td>' +
                    '<b>' + item.FullName + '</b><br>' +
                    '<i class="fas fa-phone fa-xs text-muted"></i> ' + item.PhoneNumber + '<br>' +
                    '<i class="fas fa-envelope fa-xs text-muted"></i> ' + item.Email +
                '</td>' +
                '<td class="text-center">' + formTypeBadge + '</td>' +
                '<td>' + contentHtml + '</td>' +
                '<td class="text-center">' + statusBadge + historyHtml + '</td>' +
                '<td class="text-center">' + actionHtml + '</td>' +
            '</tr>';
        });

        tbody.html(html);
    },

    openUpdateModal: function(id, currentStatus, adminNote) {
        $('#modalSubmissionId').val(id);
        $('#modalStatus').val(currentStatus || 'PENDING');
        $('#modalAdminNote').val(adminNote || '');
        $('#modalUpdateStatus').modal('show');
    },

    saveStatus: function() {
        var id = $('#modalSubmissionId').val();
        var data = {
            SubmissionId: id,
            Status: $('#modalStatus').val(),
            AdminNote: $.trim($('#modalAdminNote').val())
        };

        if (data.Status === 'CONTACTED' && data.AdminNote === '') {
            alert('Vui lòng nhập ghi chú chăm sóc khách hàng!');
            return;
        }

        AjaxHelper.post(UrlRoot + "SystemManage/ContactSubmission_UpdateStatus", data, function (res) {
            if (res && res.ResponseCode > 0) {
                $('#modalUpdateStatus').modal('hide');
                ContactSubmissions.loadData(ContactSubmissions.currentPage);
                alert('Cập nhật thành công!');
            } else {
                alert('Lỗi: ' + (res ? res.Description : "Unknown"));
            }
        });
    },

    deleteRecord: function(id) {
        if (confirm('Bạn có chắc chắn muốn xóa bản ghi này không? Thao tác này không thể hoàn tác.')) {
            AjaxHelper.post(UrlRoot + "SystemManage/ContactSubmission_Delete", { id: id }, function (res) {
                if (res && res.ResponseCode > 0) {
                    ContactSubmissions.loadData(ContactSubmissions.currentPage);
                } else {
                    alert('Lỗi: ' + (res ? res.Description : "Unknown"));
                }
            });
        }
    }
};

$(document).ready(function() {
    if ($('#viewContactSubmissions').length > 0) {
        ContactSubmissions.init();
    }
});
