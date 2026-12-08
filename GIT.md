# Git 操作手册

团队四个人都会用到。遇到问题先在这里查，查不到再来问。

---

## 一、第一次拿到工程

```bash
git lfs install                # 必须先跑，一次就够，装在用户级别
git clone https://github.com/Jie-123sh/CS423FZ-Sunken-Archive.git
cd CS423FZ-Sunken-Archive
```

`git lfs install` 顺序不能反。先 clone 再装，已经拉下来的模型是指针文件，得重拉一遍：

```bash
git lfs pull
```

---

## 二、日常流程

```bash
git switch -c feature/你的名字      # 建自己的分支，只做一次
git add -A
git commit -m "feat: 航海厅五件展品摆放"
git push -u origin feature/你的名字
```

- `main` 不要直接推。
- 每周三 20:00 前，各自把自己的分支合进 `main`。
- 合并前先 `git fetch origin` 再 `git rebase origin/main`，把冲突解决在自己的分支上，别在 `main` 上解决。

提交信息用「类型: 做了什么」，类型取 `feat` / `fix` / `docs` / `chore`。一句话说清改了什么，不要写「更新」。

---

## 三、当前这个问题：远端有本地没有的提交

报错长这样：

```
! [rejected] main -> main (fetch first)
hint: Updates were rejected because the remote contains work that you do not have locally.
```

意思是远端多了一个提交（大概率是建仓库时勾了 `Add a README file`，GitHub 自动生成的那份）。

**先看清远端到底有什么：**

```bash
git fetch origin
git log origin/main --oneline -5
```

如果只有一条 `Initial commit` 或 `Create README.md`，就是自动生成的，按下面处理。如果是别人推的代码，先看清楚内容再决定，别直接覆盖。

**处理步骤：**

```bash
git pull --rebase origin main
```

大概率会停在 `README.md` 冲突上，因为远端那份和我们的同名。保留我们的版本：

```bash
git checkout --ours README.md
git add README.md
git rebase --continue
```

然后推送：

```bash
git push origin main
```

> `--ours` 在 rebase 里的含义和 merge 时相反：它指的是"正在被重放的那一侧"，也就是我们本地的提交。方向弄反会把中文 README 换成 GitHub 自动生成的那份空模板。

---

## 四、网络类报错怎么判断

| 报错 | 含义 | 怎么办 |
|---|---|---|
| `CONNECT tunnel failed, response 502` | 代理网关返回 502 | 代理的问题，不是仓库的问题。等一会儿或换网络 |
| `schannel: server closed abruptly` | 连接被中断 | 同上，网络抖动 |
| `Could not resolve host` | DNS 不通 | 检查网络连接 |
| `Bad Gateway` + `info/lfs` | GitHub LFS 服务临时故障 | 关掉锁定校验：`git config "lfs.<仓库URL>/info/lfs.locksverify" false` |
| `Authentication failed` | 凭证过期 | Windows 凭据管理器里删掉 github 的条目，下次 push 重新登录 |
| `Support for password authentication was removed` | GitHub 不再接受账号密码 | 要用 Personal Access Token，见下 |

**排查是不是代理的问题：**

```bash
git config --get http.proxy
git config --get https.proxy
curl -s -o /dev/null -w "%{http_code}\n" https://github.com
```

`curl` 返回 200 说明网络通，200 之外就是链路问题。

**必须用 token 的情况**（密码认证已被 GitHub 废弃）：

1. 打开 https://github.com/settings/tokens
2. Generate new token (classic)
3. 勾 `repo` 一项就够
4. 复制那串 token，push 时密码栏粘它

token 只显示一次，存好。

---

## 五、GitHub 上要手点的两件事

### 加队友

`Settings > Collaborators > Add people`，输入对方 GitHub 用户名，角色选 **Write**。

对方要接受邀请才能推代码。邀请邮件常进垃圾箱，让他自己看 GitHub 右上角的通知。

### 保护 main

`Settings > Branches > Branch protection rules > Add rule`

- Branch name pattern：`main`
- 往下拉到 `Rules applied to everyone including administrators`
- 勾 **Do not allow force pushes**

这一项防止有人 `push -f` 冲掉别人的提交，一旦发生不可逆。

`Require a pull request before merging` 可勾可不勾，四个人的团队走 PR 会慢。至少把 force push 那条锁上。

---

## 六、LFS 的三个注意点

GitHub 免费账号的 LFS 配额是 **1 GB 存储 + 1 GB/月流量**，四个人共用一个仓库，流量吃紧。

1. **`.blend` 不要入库。** 一个几十兆，Unity 只用 `.fbx`。源文件放本地或 `_private/`（已在 `.gitignore` 里排除）。
2. **每次 clone 都算流量。** 不要动辄重新 clone，用 `git pull` 增量更新。
3. **加完第一个模型后验证一次：**

```bash
git lfs ls-files
```

应该能看到那个 fbx 被列出。如果列表是空的、但文件确实提交了，说明 `.gitattributes` 没生效，那个模型会以完整二进制进主库，几百兆之后没法瘦身——**这个检查只在第一次加模型时做一次就够，但必须做**。

---

## 七、最容易踩的三个坑

| 坑 | 后果 | 避免 |
|---|---|---|
| 直接改 `Main.unity` | 场景冲突无法手工解决，整场报废 | 只有一个人改主场景，其他人交 prefab |
| 忘了 `.meta` | prefab 引用全丢，打开场景一片空白 | 用 `git add -A`，别手动挑文件 |
| 提交了 `Library/` | 仓库暴涨到几个 G，不可逆 | 提交前跑 `git status`，看到 `Library/` 就停下 |
