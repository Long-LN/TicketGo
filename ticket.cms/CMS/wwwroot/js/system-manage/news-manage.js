window.NewsManage = {
    /* ================= Xử lý gọi View ================= */
    // Lưu tham số hiện tại để dùng khi chuyển trang
    articleFormRequest: null,
    articleCreateFormCache: null,
    articleCreateFormCacheAt: 0,
    articleCreateFormCacheVersion: 0,
    articleCreateFormPreloadRequest: null,
    articleCreateFormCacheDuration: 60000,

    loadNewsManageData: function (pageIndex) {
        // Cập nhật hoặc khởi tạo params
        this.currentParams = {
            keyWord: $.trim($('#txtSearch').val() || '') || null,
            categoryID: $('#ddlCategory').val() || null,
            status: $('#ddlActive').val() || null,
            fromDate: $('#txtFromDate').val() || null,
            toDate: $('#txtToDate').val() || null,
            pageIndex: pageIndex || 1, // Dùng trang truyền vào hoặc mặc định là 1
            pageSize: 20
        };

        TableRenderer.load({
            url: UrlRoot + "SystemManage/NewsManage_Partial",
            container: "#show-table-body",
            paginationContainer: "#pagination-container", // Container chứa nút phân trang
            params: this.currentParams,
            funcName: "NewsManage.changePage",
            onSuccess: function () {
                var total = parseInt($('#hdTotalRecords').val(), 10);
                if (total === 0)
                {
                    $('#pagination-container').html('<div class="text-muted small py-2">Tổng: 0 bản ghi</div>');
                }
                else if (total > 0)
                {
                    var lastPage = Math.ceil(total / Number(NewsManage.currentParams.pageSize));
                    if (NewsManage.currentParams.pageIndex > lastPage)
                    {
                        NewsManage.loadNewsManageData(lastPage);
                    }
                }
            }
        });
    },

    // Hàm này sẽ được các nút phân trang gọi (Server-side)
    changePage: function (pageIndex) {
        this.loadNewsManageData(pageIndex);
    },

    loadNewsCategory: function (categoryID) {
        if (typeof Utils.Loading === "function")
        {
            Utils.Loading();
        }
        var $host = $('#newsCategoryModalHost');
        $host.empty();
        $.ajax({
            url: UrlRoot + "SystemManage/NewsCategory_Info",
            data: { categoryID: categoryID },
            type: 'GET',
            dataType: 'html',
            success: function (html) {
                $host.html(html);
                NewsManage.initializeCategoryForm(categoryID <= 0);
                $('#newsCategoryModal')
                    .off('hidden.bs.modal.newsCategory')
                    .on('hidden.bs.modal.newsCategory', function () {
                        $host.empty();
                    })
                    .modal({ backdrop: 'static', keyboard: true, show: true });
            },
            error: function (xhr) {
                console.error("Lỗi nạp thông tin danh mục:", xhr.responseText);
                Swal.fire({
                    icon: 'error',
                    title: 'Thông báo',
                    text: 'Không thể tải thông tin danh mục.',
                    confirmButtonText: 'Đóng'
                });
            },
            complete: function () {
                if (typeof Utils.UnLoading === "function")
                {
                    Utils.UnLoading();
                }
            }
        });
    },

    preloadCreateNewsArticleForm: function () {
        var isCacheValid = this.articleCreateFormCache
            && Date.now() - this.articleCreateFormCacheAt < this.articleCreateFormCacheDuration;
        if (isCacheValid || this.articleCreateFormPreloadRequest)
        {
            return this.articleCreateFormPreloadRequest;
        }

        var cacheVersion = this.articleCreateFormCacheVersion;
        var request = $.ajax({
            url: UrlRoot + 'SystemManage/NewsArticle_Info',
            data: { articleID: 0 },
            type: 'GET',
            dataType: 'html'
        });
        this.articleCreateFormPreloadRequest = request;
        request.done(function (html) {
            if (NewsManage.articleCreateFormCacheVersion === cacheVersion)
            {
                NewsManage.articleCreateFormCache = html;
                NewsManage.articleCreateFormCacheAt = Date.now();
            }
        }).always(function () {
            NewsManage.articleCreateFormPreloadRequest = null;
        });
        return request;
    },

    invalidateCreateNewsArticleFormCache: function () {
        this.articleCreateFormCache = null;
        this.articleCreateFormCacheAt = 0;
        this.articleCreateFormCacheVersion += 1;
    },

    loadNewsArticle: function (articleID) {
        var $modal = $('#newsArticleModal');
        var $content = $('#newsArticleModalContent');
        var isCreate = articleID <= 0;
        var isModalShown = false;
        var formHtml = null;
        var renderForm = function () {
            if (isModalShown && formHtml)
            {
                $content.html(formHtml);
            }
        };
        $content.html('<div class="news-article-loading">Đang tải biểu mẫu...</div>');
        $modal.off('shown.bs.modal').one('shown.bs.modal', function () {
            isModalShown = true;
            renderForm();
        });

        var isCreateFormCached = isCreate
            && this.articleCreateFormCache
            && Date.now() - this.articleCreateFormCacheAt < this.articleCreateFormCacheDuration;
        if (isCreateFormCached)
        {
            formHtml = this.articleCreateFormCache;
        }
        else if (isCreate)
        {
            this.articleFormRequest = this.preloadCreateNewsArticleForm();
        }
        else
        {
            this.articleFormRequest = $.ajax({
                url: UrlRoot + 'SystemManage/NewsArticle_Info',
                data: { articleID: articleID },
                type: 'GET',
                dataType: 'html'
            });
        }

        if (this.articleFormRequest)
        {
            this.articleFormRequest.done(function (html) {
                formHtml = html;
                renderForm();
            }).fail(function (xhr, status) {
                if (status !== 'abort' && isModalShown)
                {
                    $content.html('<div class="alert alert-danger m-3" role="alert">Không thể tải biểu mẫu bài viết.</div>');
                }
            }).always(function () {
                NewsManage.articleFormRequest = null;
            });
        }
        $modal.modal('show');
    },

    closeArticleEditor: function () {
        if ($('#newsArticleModal').hasClass('show'))
        {
            $('#newsArticleModal').modal('hide');
            return;
        }
        window.location.reload();
    },

    generateSlug: function (text) {
        return text.toString().toLowerCase().trim()
            .normalize('NFD').replace(/[\u0300-\u036f]/g, '')
            .replace(/[\u0111\u0110]/g, 'd')
            .replace(/\s+/g, '-')
            .replace(/[^\w\-]+/g, '')
            .replace(/\-\-+/g, '-')
            .replace(/^-+|-+$/g, '')
            .substring(0, 200)
            .replace(/-+$/g, '');
    },

    initializeCategoryForm: function (isCreate) {
        var $form = $('#frmCategory');
        if (!$form.length)
        {
            return;
        }

        var $name = $('#txtCategoryName');
        var $slug = $('#hfCategorySlug');
        var generateSlugFromName = isCreate || !$.trim($slug.val() || '');
        var initialSubTags = $('#hfCategorySubTags').val() || '';
        var isProtect = ($('#hfCategoryIsProtect').val() || '').toLowerCase() === 'true';

        $('#categorySubTagList').empty();
        initialSubTags.split(',').map(function (tag) {
            return $.trim(tag);
        }).filter(function (tag) {
            return tag.length > 0;
        }).forEach(function (tag) {
            NewsManage.addCategorySubTag(tag, isProtect);
        });

        if (!isProtect && $('#categorySubTagList .news-category-subtag-row').length === 0)
        {
            NewsManage.addCategorySubTag('');
        }

        $name.off('.newsCategory').on('input.newsCategory', function () {
            if (generateSlugFromName)
            {
                $slug.val(NewsManage.generateSlug($name.val()));
            }
            NewsManage.clearCategoryFormErrors();
        });

        $('#btnAddCategorySubTag').off('.newsCategory').on('click.newsCategory', function () {
            NewsManage.addCategorySubTag('');
        });

        $form.off('submit.newsCategory').on('submit.newsCategory', function (event) {
            event.preventDefault();
            NewsManage.saveCategory(parseInt($('#hfCategoryID').val(), 10) || 0);
        });

        if (generateSlugFromName)
        {
            $slug.val(NewsManage.generateSlug($name.val()));
        }
        window.setTimeout(function () { $name.trigger('focus'); }, 150);
    },

    addCategorySubTag: function (value, isReadOnly) {
        var $row = $('<div>', { class: 'news-category-subtag-row' });
        var $input = $('<input>', {
            type: 'text',
            class: 'form-control news-category-subtag-input',
            maxlength: 500,
            placeholder: 'Nhập tên tag con (VD: Bài viết truyền thông...)',
            disabled: !!isReadOnly
        }).val(value || '');

        $input.on('input.newsCategory', function () {
            NewsManage.clearCategoryFormErrors();
        });

        $row.append($input);
        if (!isReadOnly)
        {
            var $remove = $('<button>', {
                type: 'button',
                class: 'btn btn-danger news-category-remove-tag',
                title: 'Xóa tag con',
                'aria-label': 'Xóa tag con'
            }).html('<i class="fas fa-trash-alt"></i>');
            $remove.on('click.newsCategory', function () {
                $row.remove();
            });
            $row.append($remove);
        }
        $('#categorySubTagList').append($row);
        if (!value)
        {
            $input.trigger('focus');
        }
    },

    collectCategorySubTags: function () {
        var tags = [];
        $('#categorySubTagList .news-category-subtag-input').each(function () {
            var tag = $.trim($(this).val() || '');
            if (tag)
            {
                tags.push(tag);
            }
        });
        return tags.length ? tags.join(', ') : null;
    },

    getCategoryFormData: function () {
        return {
            CategoryName: $.trim($('#txtCategoryName').val() || ''),
            Slug: $.trim($('#hfCategorySlug').val() || ''),
            SubTags: this.collectCategorySubTags(),
            IsActive: $('#chkCategoryActive').length ? $('#chkCategoryActive').is(':checked') : true
        };
    },

    validateCategoryForm: function (data) {
        var message = '';
        var hasCommaInTag = false;
        $('#categorySubTagList .news-category-subtag-input').each(function () {
            if (($(this).val() || '').indexOf(',') >= 0)
            {
                hasCommaInTag = true;
            }
        });

        this.clearCategoryFormErrors();
        if (!data.CategoryName)
        {
            message = 'Tên danh mục không được để trống.';
        }
        else if (data.CategoryName.length > 200)
        {
            message = 'Tên danh mục không được vượt quá 200 ký tự.';
        }
        else if (data.Slug.length > 200)
        {
            message = 'Slug không được vượt quá 200 ký tự.';
        }
        else if (hasCommaInTag)
        {
            message = 'Mỗi dòng chỉ được chứa một tag con, không dùng dấu phẩy.';
        }
        else if (data.SubTags && data.SubTags.length > 500)
        {
            message = 'Tag con không được vượt quá 500 ký tự.';
        }

        if (message)
        {
            if (!data.CategoryName || data.CategoryName.length > 200 || data.Slug.length > 200)
            {
                $('#txtCategoryName').addClass('is-invalid');
                $('#categoryNameError').text(message);
            }
            else
            {
                $('#categorySubTagsError').text(message).removeClass('d-none');
            }
            Swal.fire({ icon: 'warning', title: 'Dữ liệu chưa hợp lệ', text: message, confirmButtonText: 'Đóng' });
            return false;
        }
        return true;
    },

    clearCategoryFormErrors: function () {
        $('#txtCategoryName').removeClass('is-invalid');
        $('#categoryNameError').text('');
        $('#categorySubTagsError').text('').addClass('d-none');
    },

    closeCategoryModal: function () {
        $('#newsCategoryModal').modal('hide');
    },

    updateArticleSubTags: function (selectedSubTag) {
        var $subTag = $('#ddlSubTag');
        var $category = $('#ddlArticleCategory');
        if (!$subTag.length || !$category.length)
        {
            return;
        }

        var rawSubTags = $category.find('option:selected').attr('data-subtags') || '';
        var seen = new Map();
        $subTag.empty().append($('<option>', { value: '', text: '-- Chọn tag con --' }));
        rawSubTags.split(',').forEach(function (value) {
            var tag = $.trim(value);
            var key = tag.toLocaleLowerCase();
            if (!tag || seen.has(key))
            {
                return;
            }
            seen.set(key, tag);
            $subTag.append($('<option>').val(tag).text(tag));
        });

        var legacyTag = $.trim(selectedSubTag || '');
        if (legacyTag && !seen.has(legacyTag.toLocaleLowerCase()))
        {
            $subTag.append($('<option>').val(legacyTag).text(legacyTag + ' (tag cũ)'));
        }
        $subTag.val(seen.get(legacyTag.toLocaleLowerCase()) || legacyTag || '');
    },

    /* ================= Xử lý lưu thông tin ================= */
    uploadImage: function (input) {
        if (input.files && input.files[0])
        {
            var file = input.files[0];
            var extension = file.name.split('.').pop();
            var fileName = 'NewsArticle_' + new Date().getTime() + '.' + extension;
            var formData = new FormData();
            formData.append('File', file);
            formData.append('FileName', fileName);
            formData.append('FilePath', 'NewsArticle');
            AjaxHelper.upload(UrlRoot + 'Common/UploadImage', formData, function (res) {
                if (!res || !res.Status)
                {
                    Swal.fire('Thông báo', res?.message || 'Không thể tải ảnh lên.', 'error');
                    return;
                }
                $('#labelThumbnail').text(file.name);
                $('#imgPreview').attr('src', res.Extend);
                $('#previewContainer').show();
                $('#hfThumbnailUrl').val(res.Extend);
                if (!$.trim($('#hfSeoImage').val() || ''))
                {
                    $('#labelSeoImage').text('Mặc định theo ảnh bìa');
                    $('#imgPreviewSeo').attr('src', res.Extend);
                    $('#previewSeoImage').show();
                }
            });
        }
    },

    uploadSeoImage: function (input) {
        if (input.files && input.files[0])
        {
            var file = input.files[0];
            var extension = file.name.split('.').pop();
            var fileName = 'NewsArticle_SeoImage_' + new Date().getTime() + '.' + extension;
            var formData = new FormData();
            formData.append('File', file);
            formData.append('FileName', fileName);
            formData.append('FilePath', 'NewsArticle');
            AjaxHelper.upload(UrlRoot + 'Common/UploadImage', formData, function (res) {
                if (!res || !res.Status)
                {
                    Swal.fire('Thông báo', res?.message || 'Không thể tải ảnh lên.', 'error');
                    return;
                }
                $('#labelSeoImage').text(file.name);
                $('#imgPreviewSeo').attr('src', res.Extend);
                $('#previewSeoImage').show();
                $('#hfSeoImage').val(res.Extend);
            });
        }
    },

    saveCategory: function (categoryID) {
        if (categoryID > 0)
        {
            this.newsCategoryUpdate(categoryID);
        }
        else
        {
            this.newsCategoryInsert();
        }
    },

    handleCategoryResponse: function (res, onSuccess) {
        if (res?.ResponseCode === 1)
        {
            this.invalidateCreateNewsArticleFormCache();
            onSuccess(res);
        }
        else if (res?.ResponseCode <= 0)
        {
            ResponseHelper.handle(res);
        }
        else
        {
            Swal.fire({
                icon: 'error',
                title: 'Thông báo',
                text: res?.Description || 'Thao tác danh mục không thành công.'
            });
        }
    },

    newsCategoryInsert: function () {
        var data = this.getCategoryFormData();
        if (!this.validateCategoryForm(data))
        {
            return;
        }

        AjaxHelper.post(UrlRoot + "SystemManage/NewsCategory_Insert", data, function (res) {
            NewsManage.handleCategoryResponse(res, function () {
                Swal.fire({
                    icon: 'success',
                    title: 'Thành công',
                    text: res.Description || 'Thêm mới danh mục thành công.',
                    confirmButtonText: 'Đóng'
                }).then(function () {
                    NewsManage.closeCategoryModal();
                    NewsManage.loadCategoryManageData(1);
                });
            });
        });
    },

    newsCategoryUpdate: function (categoryID) {
        var data = this.getCategoryFormData();
        if (!this.validateCategoryForm(data))
        {
            return;
        }
        data.CategoryID = categoryID;

        AjaxHelper.post(UrlRoot + "SystemManage/NewsCategory_Update", data, function (res) {
            NewsManage.handleCategoryResponse(res, function () {
                Swal.fire({
                    icon: 'success',
                    title: 'Thành công',
                    text: res.Description || 'Cập nhật danh mục thành công.',
                    confirmButtonText: 'Đóng'
                }).then(function () {
                    var pageIndex = NewsManage.currentCategoryParams?.pageIndex || 1;
                    NewsManage.closeCategoryModal();
                    NewsManage.loadCategoryManageData(pageIndex);
                });
            });
        });
    },

    newsCategoryDelete: function (categoryID) {
        Swal.fire({
            icon: 'warning',
            title: 'Xác nhận xóa',
            text: 'Bạn có chắc chắn muốn xóa danh mục này không?',
            showCancelButton: true,
            confirmButtonText: 'Xóa',
            cancelButtonText: 'Hủy',
            confirmButtonColor: '#dc3545'
        }).then(function (result) {
            if (!result.isConfirmed)
            {
                return;
            }

            var data = {
                categoryID: categoryID
            };

            AjaxHelper.post(UrlRoot + "SystemManage/NewsCategory_Delete", data, function (res) {
                NewsManage.handleCategoryResponse(res, function () {
                    Swal.fire({
                        icon: 'success',
                        title: 'Thành công',
                        text: res.Description || 'Xóa danh mục thành công.',
                        confirmButtonText: 'Đóng'
                    }).then(function () {
                        var pageIndex = NewsManage.currentCategoryParams?.pageIndex || 1;
                        NewsManage.loadCategoryManageData(pageIndex);
                    });
                });
            });
        });
    },

    newsCategoryToggleStatus: function (categoryID) {
        var data = {
            categoryID: categoryID
        };

        AjaxHelper.post(UrlRoot + "SystemManage/NewsCategory_ToggleStatus", data, function (res) {
            NewsManage.handleCategoryResponse(res, function () {
                Swal.fire({
                    icon: 'success',
                    title: 'Thành công',
                    text: res.Description || 'Thay đổi trạng thái thành công.',
                    confirmButtonText: 'Đóng'
                }).then(function () {
                    var pageIndex = NewsManage.currentCategoryParams?.pageIndex || 1;
                    NewsManage.loadCategoryManageData(pageIndex);
                });
            });
        });
    },

    saveNewsArticle: function (articleID) {
        if (this.articleSavePending)
        {
            return;
        }
        if (typeof summernoteImageUploadCount !== 'undefined' && summernoteImageUploadCount > 0)
        {
            Swal.fire('Đang tải ảnh', 'Vui lòng đợi ảnh tải lên xong trước khi lưu bài viết.', 'info');
            return;
        }
        var data = this.getArticleFormData(articleID);
        this.requestArticleSave(articleID, data);
    },

    getArticleFormData: function (articleID) {
        var categoryValue = $('#ddlArticleCategory').val();
        var $content = $('#contentHTML');
        var hasEditor = !!$content.data('summernote');
        // Đồng bộ nội dung ở chế độ HTML trước khi kiểm tra editor rỗng.
        if (hasEditor && $content.summernote('codeview.isActivated'))
        {
            $content.summernote('codeview.deactivate');
        }
        var contentHtml = hasEditor ? $content.summernote('code') : $content.val();
        if (hasEditor && $content.summernote('isEmpty'))
        {
            contentHtml = '';
        }
        var thumbnailUrl = $.trim($('#hfThumbnailUrl').val() || '') || null;
        var publishedAt = $.trim($('#txtPublishAt').val() || '');
        if (publishedAt)
        {
            var parsedPublishedAt = moment(publishedAt, 'MM/DD/YYYY hh:mm A', true);
            publishedAt = parsedPublishedAt.isValid()
                ? parsedPublishedAt.format('DD/MM/YYYY HH:mm:ss')
                : publishedAt;
        }
        var data = {
            Title: $.trim($('#txtTitle').val() || '') || null,
            SubTag: $.trim($('#ddlSubTag').val() || '') || null,
            Description: $.trim($('#txtDescription').val() || '') || null,
            CategoryID: Number(categoryValue || 0),
            ThumbnailUrl: thumbnailUrl,
            ContentHTML: contentHtml || null,
            PublishAt: publishedAt || null,
            Status: $('#chkArticleActive').length
                ? ($('#chkArticleActive').is(':checked') ? 'ACTIVE' : 'HIDDEN')
                : ($('#ddlArticleStatus').val() || null),
            Slug: $.trim($('#txtSlug').val() || '') || null,
            SeoTitle: $.trim($('#txtSeoTitle').val() || '') || null,
            SeoDescription: $.trim($('#txtSeoDescription').val() || '') || null,
            SeoKeyword: $.trim($('#txtSeoKeyword').val() || '') || null,
            SeoImage: $.trim($('#hfSeoImage').val() || '') || thumbnailUrl
        };
        if (articleID > 0)
        {
            data.ArticleID = articleID;
        }
        return data;
    },

    requestArticleSave: function (articleID, data) {
        var token = $('#form-news-info input[name="__RequestVerificationToken"]').val();
        if (!token)
        {
            Swal.fire('Thông báo', 'Không thể xác thực yêu cầu. Vui lòng tải lại trang.', 'error');
            return;
        }
        this.articleSavePending = true;
        $('#btnSaveArticle').prop('disabled', true);
        var action = articleID > 0 ? 'NewsArticle_Update' : 'NewsArticle_Insert';
        $.ajax({
            type: 'POST',
            url: UrlRoot + 'SystemManage/' + action,
            headers: { 'X-CSRF-TOKEN': token },
            data: data,
            dataType: 'json',
            success: function (res) {
                if (!res || res.ResponseCode !== 1)
                {
                    if (res?.ResponseCode === -404)
                    {
                        ResponseHelper.handle(res);
                    }
                    else
                    {
                        Swal.fire('Thông báo', res?.Description || 'Không thể lưu bài viết.', 'error');
                    }
                    return;
                }
                Swal.fire({ icon: 'success', title: 'Thành công', text: res.Description || 'Đã lưu bài viết.', confirmButtonText: 'Đóng' })
                    .then(function () { window.location.reload(); });
            },
            error: function (xhr) {
                Swal.fire('Thông báo', xhr.responseJSON?.Description || 'Không thể lưu bài viết.', 'error');
            },
            complete: function () {
                NewsManage.articleSavePending = false;
                $('#btnSaveArticle').prop('disabled', false);
            }
        });
    },

    newsArticleDelete: function (articleID) {
        if (!confirm('Bạn có chắc chắn muốn xóa tin tức này không?'))
        {
            return;
        }
        this.requestArticleAction('NewsArticle_Delete', articleID);
    },

    newsArticleToggleStatus: function (articleID) {
        if (!confirm('Bạn có chắc chắn muốn thay đổi trạng thái tin tức này không?'))
        {
            return;
        }
        this.requestArticleAction('NewsArticle_ToggleStatus', articleID);
    },

    requestArticleAction: function (action, articleID) {
        if (this.articleActionPending)
        {
            return;
        }
        var token = $('#newsArticleListToken input[name="__RequestVerificationToken"]').val();
        if (!token)
        {
            Swal.fire('Thông báo', 'Không thể xác thực yêu cầu. Vui lòng tải lại trang.', 'error');
            return;
        }
        this.articleActionPending = true;
        $.ajax({
            type: 'POST',
            url: UrlRoot + 'SystemManage/' + action,
            headers: { 'X-CSRF-TOKEN': token },
            data: { articleID: articleID },
            dataType: 'json',
            success: function (res) {
                if (!res || res.ResponseCode !== 1)
                {
                    if (res?.ResponseCode === -404)
                    {
                        ResponseHelper.handle(res);
                    }
                    else
                    {
                        Swal.fire('Thông báo', res?.Description || 'Không thể cập nhật bài viết.', 'error');
                    }
                    return;
                }
                Swal.fire({ icon: 'success', title: 'Thành công', text: res.Description || 'Thao tác thành công.', confirmButtonText: 'Đóng' })
                    .then(function () {
                        NewsManage.loadNewsManageData(NewsManage.currentParams?.pageIndex || 1);
                    });
            },
            error: function (xhr) {
                Swal.fire('Thông báo', xhr.responseJSON?.Description || 'Không thể cập nhật bài viết.', 'error');
            },
            complete: function () { NewsManage.articleActionPending = false; }
        });
    },

    /* ================= Quản lý danh mục bài viết ================= */
    loadCategoryManageData: function (pageIndex) {
        this.currentCategoryParams = {
            keyword: $.trim($('#txtCategoryKeyword').val() || ''),
            status: $('#ddlCategoryStatus').val() || 'ALL',
            pageIndex: pageIndex || 1,
            pageSize: 50
        };

        TableRenderer.load({
            url: UrlRoot + "SystemManage/NewsCategoryManage_Partial",
            container: "#show-category-table-body",
            paginationContainer: "#category-pagination-container",
            btnSearch: "#btnCategorySearch",
            params: this.currentCategoryParams,
            funcName: "NewsManage.changeCategoryPage",
            showToast: false,
            onSuccess: function () {
                console.log("Dữ liệu danh mục đã được nạp thành công.");
            }
        });
    },

    changeCategoryPage: function (pageIndex) {
        this.loadCategoryManageData(pageIndex);
    }
}
