// 站內搜尋：第一次取得焦點才下載索引；清單照 ARIA 1.2 的 combobox 模式
(() => {
  const box = document.querySelector(".search");

  if (!box) {
    return;
  }

  const input = box.querySelector("input");
  const list = box.querySelector("ul");
  const status = box.querySelector("p");
  const text = box.dataset;
  let entries;
  let request;
  let results = [];
  let active = -1;

  // 選取第 position 筆，-1 是不選
  const select = (position) => {
    active = position;

    for (const option of list.querySelectorAll("a")) {
      option.setAttribute("aria-selected", option.id === "search-result-" + position);
    }

    if (position < 0) {
      input.removeAttribute("aria-activedescendant");
    } else {
      input.setAttribute("aria-activedescendant", "search-result-" + position);
      list.children[position].scrollIntoView({ block: "nearest" });
    }
  };

  const toggle = (shown) => {
    list.hidden = !shown;
    input.setAttribute("aria-expanded", shown);
    select(-1);
  };

  // 頁面標題命中排最前，其次段落標題，最後內文；同級保留索引順序，最多 10 筆
  const search = () => {
    if (!entries) {
      return;
    }

    const query = input.value.trim().toLowerCase();
    const ranks = [[], [], []];

    if (query) {
      for (const entry of entries) {
        const rank = [entry.p, entry.h, entry.x].findIndex((field) => field.toLowerCase().includes(query));

        if (rank >= 0) {
          ranks[rank].push(entry);
        }
      }
    }

    results = ranks.flat().slice(0, 10);
    list.replaceChildren(...results.map((entry, position) => {
      const item = document.createElement("li");
      const link = document.createElement("a");
      const title = document.createElement("b");

      // 選項就是連結本身：放在 role="option" 的 li 裡會變成巢狀控制項
      item.setAttribute("role", "none");
      link.id = "search-result-" + position;
      link.setAttribute("role", "option");
      link.href = entry.u;
      link.tabIndex = -1;
      title.textContent = entry.p;
      link.append(title, " ", entry.h);
      item.append(link);

      return item;
    }));
    toggle(results.length > 0);
    status.textContent = !query ? "" : results.length === 1 ? text.one : results.length ? text.count.replace("{0}", results.length) : text.none;
  };

  // 下載失敗時清掉 request，下次取得焦點再試
  input.addEventListener("focus", () => {
    request ??= fetch(text.index)
      .then((response) => response.json())
      .then((data) => {
        entries = data;
        search();
      })
      .catch(() => {
        request = null;
      });
  });

  // 選字中的半成品不拿來搜尋，選完字（compositionend）再搜尋
  input.addEventListener("input", (event) => {
    if (!event.isComposing) {
      search();
    }
  });
  input.addEventListener("compositionend", search);

  input.addEventListener("keydown", (event) => {
    // 選字時的 Enter、方向鍵屬於輸入法；Safari 確認選字是 isComposing false、keyCode 229
    if (event.isComposing || event.keyCode === 229 || list.hidden) {
      return;
    }

    if (event.key === "ArrowDown" || event.key === "ArrowUp") {
      event.preventDefault();
      select(event.key === "ArrowDown" ? (active + 1) % results.length : (active > 0 ? active : results.length) - 1);
    } else if (event.key === "Enter" && active >= 0) {
      event.preventDefault();
      location.href = results[active].u;
    } else if (event.key === "Escape") {
      event.preventDefault();
      toggle(false);
    }
  });

  // 手機沒有 Esc：點按搜尋區塊外面就關閉；不用 blur，Safari 會點不到結果
  document.addEventListener("pointerdown", (event) => {
    if (!box.contains(event.target)) {
      toggle(false);
    }
  });

  box.hidden = false;
})();
