// 会員管理システム 操作マニュアルの、表示時の処理（PDF への変換のときも動く）。
//   1. 目次のページ番号を入れる（data-ref に書いた id のページが、何ページ目かを数える）
//   2. 内容がはみ出しているページに印を付ける（data-overflow。ブラウザーでは赤い枠になる。build-pdf.ps1 が、これを見て知らせる）
(function () {
	var numbered = Array.prototype.slice.call(document.querySelectorAll('.page.numbered'));

	Array.prototype.forEach.call(document.querySelectorAll('[data-ref]'), function (el) {
		var target = document.getElementById(el.getAttribute('data-ref'));
		var index = numbered.indexOf(target);
		el.textContent = index >= 0 ? String(index + 1) : '?';
	});

	function markOverflow() {
		Array.prototype.forEach.call(document.querySelectorAll('.page'), function (page) {
			var style = getComputedStyle(page);
			var limit = page.getBoundingClientRect().bottom - parseFloat(style.paddingBottom);
			var over = false;
			Array.prototype.forEach.call(page.children, function (child) {
				if (getComputedStyle(child).position === 'absolute') { return; }
				if (child.getBoundingClientRect().bottom > limit + 1) { over = true; }
			});
			if (over) { page.setAttribute('data-overflow', ''); } else { page.removeAttribute('data-overflow'); }
		});
	}

	markOverflow();
	window.addEventListener('load', markOverflow);
})();
