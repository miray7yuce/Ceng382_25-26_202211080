(function () {
    'use strict';

    // ── Lightbox ──────────────────────────────────────
    const overlay     = document.getElementById('lightbox');
    const lightboxImg = document.getElementById('lightboxImg');
    const lightboxCap = document.getElementById('lightboxCaption');
    const closeBtn    = document.getElementById('lightboxClose');

    function openLightbox(src, caption) {
        lightboxImg.src         = src;
        lightboxImg.alt         = caption;
        lightboxCap.textContent = caption;
        overlay.classList.add('active');
        document.body.style.overflow = 'hidden';
    }

    function closeLightbox() {
        overlay.classList.remove('active');
        document.body.style.overflow = '';
        setTimeout(() => { lightboxImg.src = ''; }, 300);
    }

    if (overlay) {
        document.querySelectorAll('.gallery-item').forEach(function (card) {
            card.addEventListener('click', function () {
                openLightbox(card.dataset.src, card.dataset.caption);
            });
        });

        closeBtn.addEventListener('click', closeLightbox);
        overlay.addEventListener('click', function (e) {
            if (e.target === overlay) closeLightbox();
        });
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') closeLightbox();
        });
    }

    // ── Upload toggle ─────────────────────────────────
    const uploadToggle  = document.getElementById('uploadToggle');
    const uploadFormWrap = document.getElementById('uploadFormWrap');
    const uploadCancel  = document.getElementById('uploadCancel');
    const uploadFileInput = document.getElementById('UploadFile');
    const uploadFileName  = document.getElementById('uploadFileName');

    if (uploadToggle && uploadFormWrap) {
        uploadToggle.addEventListener('click', function () {
            uploadFormWrap.classList.toggle('open');
            const isOpen = uploadFormWrap.classList.contains('open');
            uploadToggle.style.borderBottomLeftRadius  = isOpen ? '0' : '6px';
            uploadToggle.style.borderBottomRightRadius = isOpen ? '0' : '6px';
        });

        uploadCancel.addEventListener('click', function () {
            uploadFormWrap.classList.remove('open');
            uploadToggle.style.borderBottomLeftRadius  = '6px';
            uploadToggle.style.borderBottomRightRadius = '6px';
        });

        // Seçilen dosya adını göster
        uploadFileInput.addEventListener('change', function () {
            uploadFileName.textContent = this.files.length > 0
                ? this.files[0].name
                : 'Choose a file…';
        });
    }

})();