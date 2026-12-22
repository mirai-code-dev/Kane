// O Scalar tira o grupo do DOM ao fechar, então o fade de saída não cabe em CSS puro:
// seguramos o clique, deixamos o grupo esmaecer e só então repetimos o clique.
(function () {
  if (matchMedia('(prefers-reduced-motion: reduce)').matches) return;

  var DURACAO_MS = 250;
  var liberando = false;

  document.addEventListener('click', function (e) {
    if (liberando) return;
    var botao = e.target.closest && e.target.closest('.t-doc__sidebar button[aria-expanded="true"]');
    if (!botao) return;
    var grupo = botao.closest('li');
    var lista = grupo && grupo.querySelector(':scope > ul');
    if (!lista || lista.hasAttribute('data-kane-closing')) return;

    e.stopImmediatePropagation();
    e.preventDefault();
    lista.setAttribute('data-kane-closing', '');
    setTimeout(function () {
      liberando = true;
      botao.click();
      liberando = false;
    }, DURACAO_MS);
  }, true);
})();
