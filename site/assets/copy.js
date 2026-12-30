// 替每個有標籤的程式碼框加上複製按鈕，複製結果顯示在共用的 aria-live 提示裡
(() => {
  const english = document.documentElement.lang === "en";
  const status = document.createElement("p");
  let timer;

  status.className = "toast";
  status.setAttribute("aria-live", "polite");
  document.body.append(status);

  for (const pre of document.querySelectorAll("pre[data-label]")) {
    const box = document.createElement("div");
    const button = document.createElement("button");

    box.className = "code";
    box.dataset.label = pre.dataset.label;
    button.type = "button";
    button.textContent = english ? "Copy" : "複製";
    button.setAttribute("aria-label", (english ? "Copy: " : "複製：") + pre.dataset.label);
    button.addEventListener("click", () => {
      navigator.clipboard.writeText(pre.querySelector("code").textContent.replace(/\n$/, "")).then(() => {
        status.textContent = english ? "Copied" : "已複製";
        clearTimeout(timer);
        timer = setTimeout(() => {
          status.textContent = "";
        }, 2000);
      });
    });

    pre.before(box);
    box.append(button, pre);
  }
})();
