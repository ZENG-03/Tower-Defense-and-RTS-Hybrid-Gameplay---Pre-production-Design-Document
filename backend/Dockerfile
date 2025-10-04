FROM python:3.10-slim
WORKDIR /app
COPY . /app
RUN python -m pip install --upgrade pip && python -m pip install -r requirements.txt
EXPOSE 5001
ENV FLASK_APP=expeditions_service.py
CMD ["python", "expeditions_service.py"]

# Dockerfile内容简短总结
该Dockerfile用于构建基于Python 3.10的Flask应用（`expeditions_service.py`）运行环境，核心步骤如下：
1. **基础镜像**：使用轻量级的`python:3.10-slim`镜像作为基础
2. **工作目录**：设置容器内工作目录为`/app`
3. **文件复制**：将本地当前目录所有文件复制到容器`/app`目录下
4. **依赖安装**：升级`pip`工具，并通过`requirements.txt`安装项目依赖
5. **端口暴露**：暴露容器内`5001`端口（用于外部访问应用）
6. **环境变量**：设置`FLASK_APP`环境变量，指定Flask入口文件为`expeditions_service.py`
7. **启动命令**：容器启动时执行`python expeditions_service.py`，运行Flask应用
