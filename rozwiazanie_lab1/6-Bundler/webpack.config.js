'use strict';

const path = require('path');
const HtmlWebpackPlugin = require('html-webpack-plugin');

module.exports = (env, argv) => {
    const produkcja = argv.mode === 'production';
    const targets = env.targets ?? 'defaults';

    return {
        entry: './src/index.js',
        target: `browserslist:${targets}`,
        output: {
            path: path.resolve(__dirname, 'dist'),
            filename: produkcja ? 'bundle.[contenthash].js' : 'bundle.js',
            clean: true
        },
        devtool: produkcja ? 'source-map' : 'eval-source-map',
        module: {
            rules: [
                {
                    test: /\.js$/,
                    exclude: /node_modules/,
                    use: {
                        loader: 'babel-loader',
                        options: {
                            presets: [['@babel/preset-env', { targets }]]
                        }
                    }
                },
                {
                    test: /\.css$/,
                    use: ['style-loader', 'css-loader']
                }
            ]
        },
        plugins: [
            new HtmlWebpackPlugin({ template: './src/index.html' })
        ],
        devServer: {
            static: path.resolve(__dirname, 'dist'),
            port: 8080,
            hot: true,
            open: false
        }
    };
};
